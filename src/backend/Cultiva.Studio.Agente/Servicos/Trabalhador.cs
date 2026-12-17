using System.Text.Json;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>Busca tarefas na API e executa uma por vez (importar, exportar, limpar).</summary>
public class Trabalhador : BackgroundService
{
    private static readonly string[] Extensoes = [".mp4", ".mov", ".m4v", ".mts", ".m2ts", ".avi", ".mkv"];
    private const string PastaStudio = "_studio";

    private readonly ApiCliente _api;
    private readonly Ffmpeg _ffmpeg;
    private readonly Transcritor _transcritor;
    private readonly Indice _indice;
    private readonly Estado _estado;
    private readonly Configuracao _config;

    private DateTime _ultimaTarefa = DateTime.UtcNow;
    private DateTime _ultimoSinal = DateTime.MinValue;
    private bool _partidaEnviada;

    public Trabalhador(ApiCliente api, Ffmpeg ffmpeg, Transcritor transcritor, Indice indice, Estado estado, Configuracao config)
    {
        _api = api;
        _ffmpeg = ffmpeg;
        _transcritor = transcritor;
        _indice = indice;
        _estado = estado;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        Log.Info($"Agente {ApiCliente.Versao} iniciado.");
        while (!parar.IsCancellationRequested)
        {
            try
            {
                if (!_api.Configurado)
                {
                    _estado.Definir(false, false, "Falta configurar o token");
                    await Task.Delay(TimeSpan.FromSeconds(3), parar);
                    continue;
                }

                if (!_partidaEnviada || DateTime.UtcNow - _ultimoSinal > TimeSpan.FromSeconds(20))
                {
                    await _api.SinalAsync(partida: !_partidaEnviada, parar);
                    _partidaEnviada = true;
                    _ultimoSinal = DateTime.UtcNow;
                }

                if (_config.Pausado)
                {
                    _estado.Definir(true, false, "Pausado");
                    await Task.Delay(TimeSpan.FromSeconds(5), parar);
                    continue;
                }

                var tarefa = await _api.ProximaTarefaAsync(parar);
                _ultimoSinal = DateTime.UtcNow;
                if (tarefa is null)
                {
                    _estado.Definir(true, false, "Conectado, aguardando tarefas");
                    // 3 s enquanto há uso recente; 15 s depois de 10 min parado
                    var ocioso = DateTime.UtcNow - _ultimaTarefa > TimeSpan.FromMinutes(10);
                    await Task.Delay(TimeSpan.FromSeconds(ocioso ? 15 : 3), parar);
                    continue;
                }

                _ultimaTarefa = DateTime.UtcNow;
                await ExecutarAsync(tarefa, parar);
            }
            catch (OperationCanceledException) when (parar.IsCancellationRequested) { break; }
            catch (AcessoNegadoException ex)
            {
                _estado.Definir(false, false, "Token recusado: gere outro no site", ex.Message);
                Log.Erro("Token recusado pela API.", ex);
                await Esperar(TimeSpan.FromSeconds(30), parar);
            }
            catch (Exception ex)
            {
                _estado.Definir(false, false, "Sem conexão com o Cultiva", ex.Message);
                Log.Erro("Falha ao falar com a API.", ex);
                await Esperar(TimeSpan.FromSeconds(10), parar);
            }
        }
    }

    private async Task ExecutarAsync(TarefaAgente tarefa, CancellationToken parar)
    {
        Log.Info($"Tarefa {tarefa.Id}: {tarefa.Tipo}");
        using var cancelada = CancellationTokenSource.CreateLinkedTokenSource(parar);
        try
        {
            object? resultado = tarefa.Tipo switch
            {
                TipoTarefa.Importar or TipoTarefa.Transcrever => await ImportarAsync(tarefa, Ler<ParametrosImportar>(tarefa), cancelada),
                TipoTarefa.Exportar => await ExportarAsync(tarefa, Ler<ParametrosExportar>(tarefa), cancelada),
                TipoTarefa.Limpar => await LimparAsync(tarefa, Ler<ParametrosLimpar>(tarefa), cancelada),
                _ => throw new InvalidOperationException($"Tipo de tarefa desconhecido: {tarefa.Tipo}")
            };
            var mensagem = resultado is ResultadoTarefa r ? r.Mensagem : "Concluída.";
            await _api.ConcluirAsync(tarefa.Id, true, mensagem, resultado, parar);
            Log.Info($"Tarefa {tarefa.Id} concluída: {mensagem}");
        }
        catch (OperationCanceledException) when (!parar.IsCancellationRequested)
        {
            Log.Info($"Tarefa {tarefa.Id} cancelada pelo usuário.");
            _estado.Avisar("Cultiva Studio", "Tarefa cancelada.");
        }
        catch (Exception ex) when (!parar.IsCancellationRequested)
        {
            Log.Erro($"Tarefa {tarefa.Id} falhou.", ex);
            _estado.Avisar("Cultiva Studio: erro", ex.Message);
            try { await _api.ConcluirAsync(tarefa.Id, false, ex.Message, null, parar); }
            catch (Exception ex2) { Log.Erro("Não foi possível avisar a API do erro.", ex2); }
        }
        finally
        {
            _transcritor.Liberar();
        }
    }

    public record ResultadoTarefa(string Mensagem, string? Pasta = null, List<string>? Arquivos = null, int? Clipes = null);

    // ── Importar ────────────────────────────────────────────────────────────

    private async Task<ResultadoTarefa> ImportarAsync(TarefaAgente tarefa, ParametrosImportar p, CancellationTokenSource cts)
    {
        var ct = cts.Token;
        var pasta = p.CaminhoPasta;
        if (!Directory.Exists(pasta))
            throw new DirectoryNotFoundException($"Pasta não encontrada neste PC: {pasta}");
        if (await _ffmpeg.VerificarAsync(ct) is { } erroFfmpeg)
            throw new InvalidOperationException(erroFfmpeg);

        var arquivos = Directory.EnumerateFiles(pasta, "*.*", SearchOption.AllDirectories)
            .Where(a => Extensoes.Contains(Path.GetExtension(a).ToLowerInvariant()))
            .Where(a => !Path.GetRelativePath(pasta, a).Split(Path.DirectorySeparatorChar).Contains(PastaStudio, StringComparer.OrdinalIgnoreCase))
            .Where(a => !a.EndsWith(".parcial.mp4", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (arquivos.Count == 0)
            throw new InvalidOperationException($"Nenhum vídeo encontrado em {pasta}.");

        // 1. Ler os arquivos (0–10%)
        await Progresso(tarefa, cts, 1, $"Lendo {arquivos.Count} arquivos...", StatusGravacao.Importando);
        var encontrados = new List<ClipeEncontrado>();
        var midias = new Dictionary<string, Ffmpeg.Midia>(StringComparer.OrdinalIgnoreCase);
        for (var k = 0; k < arquivos.Count; k++)
        {
            try
            {
                var m = await _ffmpeg.ProbeAsync(arquivos[k], ct);
                if (m.Duracao <= 0 || m.Largura == 0) { Log.Info($"Ignorado (sem vídeo): {arquivos[k]}"); continue; }
                var relativo = Path.GetRelativePath(pasta, arquivos[k]);
                midias[relativo] = m;
                encontrados.Add(new ClipeEncontrado
                {
                    NomeArquivo = Path.GetFileName(arquivos[k]),
                    CaminhoRelativo = relativo,
                    DuracaoSeg = m.Duracao,
                    Largura = m.Largura,
                    Altura = m.Altura,
                    Fps = m.Fps,
                    DtGravacao = m.Criacao
                });
            }
            catch (Exception ex) { Log.Erro($"Não foi possível ler {arquivos[k]}", ex); }
            await Progresso(tarefa, cts, 1 + 9 * (k + 1) / arquivos.Count, $"Lendo arquivos ({k + 1} de {arquivos.Count})", StatusGravacao.Importando);
        }
        if (encontrados.Count == 0)
            throw new InvalidOperationException("Nenhum dos arquivos pôde ser lido como vídeo.");

        var registrados = await _api.RegistrarClipesAsync(p.GravacaoId, encontrados, ct);

        // 2. Proxy e capa (10–45%)
        var pastaProxy = Path.Combine(pasta, PastaStudio, "proxy");
        for (var k = 0; k < registrados.Count; k++)
        {
            var c = registrados[k];
            var original = Path.Combine(pasta, c.CaminhoRelativo);
            var proxy = Path.Combine(pastaProxy, $"{c.Id}.mp4");
            var capa = Path.Combine(pastaProxy, $"{c.Id}.jpg");
            await Progresso(tarefa, cts, 10 + 35 * k / registrados.Count,
                $"Gerando versão leve ({k + 1} de {registrados.Count}): {Path.GetFileName(original)}", StatusGravacao.Importando);

            var dataOriginal = File.GetLastWriteTimeUtc(original);
            if (!File.Exists(proxy) || File.GetLastWriteTimeUtc(proxy) < dataOriginal)
                await _ffmpeg.GerarProxyAsync(original, proxy, ct);
            if (!File.Exists(capa))
                await _ffmpeg.GerarCapaAsync(original, midias.TryGetValue(c.CaminhoRelativo, out var m) ? m.Duracao : 1, capa, ct);

            _indice.Registrar(c.Id, new Indice.ArquivosClipe(original, proxy, capa, pasta));
        }

        // 3. Transcrição (45–100%)
        var transcritos = 0;
        if (p.Transcrever)
        {
            if (_transcritor.Verificar() is { } erroModelo)
                throw new InvalidOperationException(erroModelo);

            var pendentes = registrados.Where(c => p.Retranscrever || !c.Transcrito).ToList();
            var temp = Path.Combine(Path.GetTempPath(), "CultivaStudio");
            Directory.CreateDirectory(temp);

            for (var k = 0; k < pendentes.Count; k++)
            {
                var c = pendentes[k];
                var original = Path.Combine(pasta, c.CaminhoRelativo);
                await Progresso(tarefa, cts, 45 + 55 * k / pendentes.Count,
                    $"Transcrevendo ({k + 1} de {pendentes.Count}): {Path.GetFileName(original)}", StatusGravacao.Transcrevendo);

                var palavras = new List<Palavra>();
                if (midias.TryGetValue(c.CaminhoRelativo, out var m) && m.TemAudio)
                {
                    var wav = Path.Combine(temp, $"{c.Id}.wav");
                    try
                    {
                        await _ffmpeg.ExtrairAudioAsync(original, wav, ct);
                        palavras = await _transcritor.TranscreverAsync(wav, ct);
                    }
                    finally { TentarApagar(wav); }
                }
                await _api.EnviarTranscricaoAsync(c.Id, palavras, ct);
                transcritos++;
            }
        }

        var msg = $"{registrados.Count} clipes prontos" + (p.Transcrever ? $", {transcritos} transcritos." : ".");
        _estado.Avisar("Cultiva Studio", $"Importação concluída: {msg}");
        return new ResultadoTarefa(msg, pasta, Clipes: registrados.Count);
    }

    // ── Exportar ────────────────────────────────────────────────────────────

    private async Task<ResultadoTarefa> ExportarAsync(TarefaAgente tarefa, ParametrosExportar p, CancellationTokenSource cts)
    {
        var ct = cts.Token;
        if (await _ffmpeg.VerificarAsync(ct) is { } erroFfmpeg)
            throw new InvalidOperationException(erroFfmpeg);

        foreach (var item in p.Itens)
            if (!File.Exists(item.Origem))
                throw new FileNotFoundException($"Arquivo original não encontrado neste PC: {item.Origem}");

        Directory.CreateDirectory(p.PastaDestino);
        // Exportação anterior: remove os clipes antigos para a numeração não misturar
        foreach (var antigo in Directory.EnumerateFiles(p.PastaDestino, "*.mp4"))
            TentarApagar(antigo);

        var gerados = new List<string>();
        for (var k = 0; k < p.Itens.Count; k++)
        {
            var item = p.Itens[k];
            await Progresso(tarefa, cts, 100 * k / p.Itens.Count, $"Renderizando {k + 1} de {p.Itens.Count}: {item.Arquivo}", null);
            await _ffmpeg.RenderizarAsync(item, Path.Combine(p.PastaDestino, item.Arquivo), p.Vertical, p.NormalizarVolume, ct);
            gerados.Add(item.Arquivo);
        }

        foreach (var texto in p.ArquivosTexto)
        {
            var nome = Path.GetFileName(texto.Nome); // nunca sai da pasta de destino
            await File.WriteAllTextAsync(Path.Combine(p.PastaDestino, nome), texto.Conteudo, new System.Text.UTF8Encoding(true), ct);
            gerados.Add(nome);
        }

        _indice.RegistrarExportacao(p.PastaDestino);
        _estado.Avisar("Cultiva Studio", $"Exportação pronta: {p.Titulo}");
        return new ResultadoTarefa($"{p.Itens.Count} clipes exportados.", p.PastaDestino, gerados);
    }

    // ── Limpar ──────────────────────────────────────────────────────────────

    private async Task<ResultadoTarefa> LimparAsync(TarefaAgente tarefa, ParametrosLimpar p, CancellationTokenSource cts)
    {
        long bytes = 0;
        foreach (var pasta in p.Pastas)
        {
            var alvo = Path.Combine(pasta, PastaStudio);
            await Progresso(tarefa, cts, 50, $"Limpando {alvo}", null);
            if (Directory.Exists(alvo))
            {
                bytes += Directory.EnumerateFiles(alvo, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                Directory.Delete(alvo, recursive: true);
            }
            _indice.RemoverPasta(pasta);
        }
        var gb = bytes / 1024d / 1024 / 1024;
        return new ResultadoTarefa($"{gb:0.0} GB liberados (originais intactos).");
    }

    // ── Apoio ───────────────────────────────────────────────────────────────

    /// <summary>Envia o progresso; se o usuário cancelou no site, cancela a execução.</summary>
    private async Task Progresso(TarefaAgente tarefa, CancellationTokenSource cts, int progresso, string mensagem, StatusGravacao? status)
    {
        _estado.Definir(true, true, mensagem);
        var continuar = await _api.ProgressoAsync(tarefa.Id, progresso, mensagem, status is null ? null : (int)status, cts.Token);
        if (!continuar) cts.Cancel();
        cts.Token.ThrowIfCancellationRequested();
    }

    private static T Ler<T>(TarefaAgente tarefa) where T : new() =>
        tarefa.Parametros is { } p ? p.Deserialize<T>(ApiCliente.Json) ?? new T() : new T();

    private static void TentarApagar(string arquivo)
    {
        try { if (File.Exists(arquivo)) File.Delete(arquivo); } catch { /* fica para a próxima */ }
    }

    private static async Task Esperar(TimeSpan tempo, CancellationToken ct)
    {
        try { await Task.Delay(tempo, ct); } catch (OperationCanceledException) { }
    }
}
