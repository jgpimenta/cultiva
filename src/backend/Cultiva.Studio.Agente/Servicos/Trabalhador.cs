using System.Diagnostics;
using System.Text.Json;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>Busca tarefas na API e executa uma por vez (hoje, transcrever o áudio dos vídeos).</summary>
public class Trabalhador : BackgroundService
{
    private readonly ApiCliente _api;
    private readonly Ffmpeg _ffmpeg;
    private readonly Transcritor _transcritor;
    private readonly Estado _estado;
    private readonly Configuracao _config;

    private DateTime _ultimaTarefa = DateTime.UtcNow;
    private DateTime _ultimoSinal = DateTime.MinValue;
    private bool _partidaEnviada;

    public Trabalhador(ApiCliente api, Ffmpeg ffmpeg, Transcritor transcritor, Estado estado, Configuracao config)
    {
        _api = api;
        _ffmpeg = ffmpeg;
        _transcritor = transcritor;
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
            var resultado = tarefa.Tipo switch
            {
                TipoTarefa.TranscreverAudio => await TranscreverAsync(tarefa, Ler<ParametrosTranscrever>(tarefa), cancelada),
                _ => throw new InvalidOperationException($"Tarefa desconhecida ({tarefa.Tipo}). Atualize o agente do Studio.")
            };
            await _api.ConcluirAsync(tarefa.Id, true, resultado.Mensagem, resultado, parar);
            Log.Info($"Tarefa {tarefa.Id} concluída: {resultado.Mensagem}");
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

    public record ResultadoTarefa(string Mensagem, string Arquivo, double SegundosGastos, string? Motor);

    // ── Transcrever ─────────────────────────────────────────────────────────

    private async Task<ResultadoTarefa> TranscreverAsync(TarefaAgente tarefa, ParametrosTranscrever p, CancellationTokenSource cts)
    {
        var ct = cts.Token;
        var relogio = Stopwatch.StartNew();
        if (await _ffmpeg.VerificarAsync(ct) is { } erroFfmpeg)
            throw new InvalidOperationException(erroFfmpeg);
        if (_transcritor.Verificar() is { } erroModelo)
            throw new InvalidOperationException(erroModelo);

        var arquivo = Midias.Escolher(p.Caminho);
        var nome = Path.GetFileName(arquivo);
        await Progresso(tarefa, cts, 1, $"Preparando {nome}");
        var midia = await _ffmpeg.ProbeAsync(arquivo, ct);
        if (!midia.TemAudio) throw new InvalidOperationException($"{nome} não tem áudio.");

        // Arquivo temporário só durante a transcrição; nada é gravado na pasta do usuário
        var temp = Path.Combine(Path.GetTempPath(), "CultivaStudio");
        Directory.CreateDirectory(temp);
        var wav = Path.Combine(temp, $"{tarefa.Id}.wav");
        List<Palavra> palavras;
        try
        {
            await _ffmpeg.ExtrairAudioAsync(arquivo, wav, ct);
            await Progresso(tarefa, cts, 5, $"Transcrevendo {nome}");

            // Avisa a API no máximo a cada 3 s (é também quando descobre um cancelamento)
            var ultimoAviso = Stopwatch.StartNew();
            palavras = await _transcritor.TranscreverAsync(wav, async segundo =>
            {
                if (ultimoAviso.Elapsed < TimeSpan.FromSeconds(3) || midia.Duracao <= 0) return;
                var parte = Math.Clamp(segundo / (double)midia.Duracao, 0, 1);
                await Progresso(tarefa, cts, 5 + (int)(90 * parte), $"Transcrevendo {nome}");
                ultimoAviso.Restart();
            }, ct);
        }
        finally { TentarApagar(wav); }

        if (palavras.Count == 0) throw new InvalidOperationException($"Nenhuma fala encontrada em {nome}.");
        await _api.EnviarTranscricaoAsync(tarefa.Id, arquivo, midia.Duracao, palavras, ct);

        var gasto = Math.Round(relogio.Elapsed.TotalSeconds, 1);
        var msg = $"{nome} transcrito em {Duracao(gasto)}.";
        _estado.Avisar("Cultiva Studio", msg);
        return new ResultadoTarefa(msg, arquivo, gasto, _transcritor.Motor);
    }

    // ── Apoio ───────────────────────────────────────────────────────────────

    /// <summary>Envia o progresso; se o usuário cancelou no site, cancela a execução.</summary>
    private async Task Progresso(TarefaAgente tarefa, CancellationTokenSource cts, int progresso, string mensagem)
    {
        _estado.Definir(true, true, mensagem);
        var continuar = await _api.ProgressoAsync(tarefa.Id, progresso, mensagem, cts.Token);
        if (!continuar) cts.Cancel();
        cts.Token.ThrowIfCancellationRequested();
    }

    private static string Duracao(double segundos) =>
        segundos < 60 ? $"{segundos:0} s" : $"{(int)(segundos / 60)} min {segundos % 60:00} s";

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
