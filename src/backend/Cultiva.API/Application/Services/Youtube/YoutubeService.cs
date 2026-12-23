using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Cultiva.API.Application.DTOs.Youtube;
using Cultiva.API.Domain.Entities.Youtube;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Cultiva.API.Infrastructure.ExternalServices.Youtube;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Cultiva.API.Application.Services.Youtube;

/// <summary>Regra de negócio violada (vira 400 no controller).</summary>
public class YoutubeRegraException(string mensagem) : Exception(mensagem);

/// <summary>Os dados foram buscados há menos de 1 hora (vira 409 no controller).</summary>
public class YoutubeSincronizacaoRecenteException(string mensagem, DateTime dtUltima) : Exception(mensagem)
{
    public DateTime DtUltima { get; } = dtUltima;
}

/// <summary>
/// Módulo YouTube: um canal por projeto, conectado pelo OAuth do Google (a conta Google
/// pode ser diferente da usada no login do Cultiva). A cada "Buscar dados atualizados"
/// grava uma foto dos indicadores de cada vídeo (histórico); o vídeo em si é só atualizado.
/// </summary>
public class YoutubeService
{
    /// <summary>Intervalo mínimo entre duas buscas de dados do mesmo projeto.</summary>
    public static readonly TimeSpan IntervaloMinimo = TimeSpan.FromHours(1);

    /// <summary>Sem a informação do YouTube, até 3 minutos conta como Short.</summary>
    private const int DuracaoMaximaShortSegundos = 180;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly CultivaDbContext _context;
    private readonly YoutubeApiClient _api;
    private readonly YoutubeProtecao _protecao;
    private readonly YoutubeOptions _opcoes;
    private readonly ILogger<YoutubeService> _logger;

    public YoutubeService(
        CultivaDbContext context,
        YoutubeApiClient api,
        YoutubeProtecao protecao,
        IOptions<YoutubeOptions> opcoes,
        ILogger<YoutubeService> logger)
    {
        _context = context;
        _api = api;
        _protecao = protecao;
        _opcoes = opcoes.Value;
        _logger = logger;
    }

    public YoutubeOptions Opcoes => _opcoes;

    // =========================================================================
    // CONTA
    // =========================================================================

    public async Task<YoutubeContaDTO?> ObterContaAsync(Guid projetoId, FuncaoNoProjeto funcao)
    {
        var projeto = await _context.Projetos.AsNoTracking()
            .Where(p => p.Id == projetoId)
            .Select(p => new { p.Id, p.Titulo })
            .FirstOrDefaultAsync();

        if (projeto is null)
        {
            return null;
        }

        var conta = await _context.YoutubeContas.AsNoTracking().FirstOrDefaultAsync(c => c.ProjetoId == projetoId);
        var ultima = await _context.YoutubeSincronizacoes.AsNoTracking()
            .Where(s => s.ProjetoId == projetoId)
            .OrderByDescending(s => s.DtCriacao)
            .Select(s => new { s.DtCriacao, s.Avisos })
            .FirstOrDefaultAsync();

        var periodoAlcance = await _context.YoutubeImpressoesDiarias.AsNoTracking()
            .Where(i => i.ProjetoId == projetoId)
            .GroupBy(i => 1)
            .Select(g => new { Inicio = g.Min(i => i.Data), Fim = g.Max(i => i.Data) })
            .FirstOrDefaultAsync();

        var videos = VideosDoCanal(projetoId, conta?.CanalId);
        var shorts = await videos.CountAsync(v => v.EhShort);
        var longos = await videos.CountAsync(v => !v.EhShort);

        return new YoutubeContaDTO
        {
            ProjetoId = projeto.Id,
            ProjetoTitulo = projeto.Titulo ?? string.Empty,
            IntegracaoConfigurada = _opcoes.Configurado,
            Conectada = conta is not null,
            CanalId = conta?.CanalId,
            CanalTitulo = conta?.CanalTitulo,
            CanalHandle = conta?.CanalHandle,
            CanalThumbnail = conta?.CanalThumbnail,
            Inscritos = conta?.Inscritos,
            DtInscritos = conta?.DtInscritos,
            DtUltimaSincronizacao = ultima?.DtCriacao,
            AvisosUltimaSincronizacao = SepararAvisos(ultima?.Avisos),
            ImpressoesDesde = periodoAlcance?.Inicio,
            ImpressoesAte = periodoAlcance?.Fim,
            TotalLongos = longos,
            TotalShorts = shorts,
            PodeGerenciarConta = PodeGerenciarConta(funcao),
            PodeAtualizar = PodeAtualizar(funcao)
        };
    }

    public static bool PodeGerenciarConta(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario or FuncaoNoProjeto.Gestor;

    public static bool PodeAtualizar(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario or FuncaoNoProjeto.Gestor or FuncaoNoProjeto.Colaborador;

    /// <summary>Endereço do Google para o usuário autorizar o acesso ao canal.</summary>
    public string CriarUrlConexao(Guid projetoId, Guid usuarioId)
    {
        GarantirConfiguracao();
        return _api.MontarUrlAutorizacao(_protecao.CriarEstado(projetoId, usuarioId));
    }

    /// <summary>Volta do Google: troca o código pelos tokens e grava a conta do projeto.</summary>
    public async Task<Guid> ConcluirConexaoAsync(string codigo, (Guid ProjetoId, Guid UsuarioId) estado, CancellationToken ct)
    {
        GarantirConfiguracao();

        var tokens = await _api.TrocarCodigoAsync(codigo, ct);
        if (string.IsNullOrEmpty(tokens.RefreshToken))
        {
            throw new YoutubeRegraException("O Google não devolveu o acesso permanente. Tente conectar de novo.");
        }

        var canal = await _api.ObterMeuCanalAsync(tokens.AccessToken, ct)
            ?? throw new YoutubeRegraException("Essa conta Google não tem canal no YouTube. Escolha a conta dona do canal.");

        var conta = await _context.YoutubeContas.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.ProjetoId == estado.ProjetoId, ct);

        if (conta is null)
        {
            conta = new YoutubeConta { ProjetoId = estado.ProjetoId };
            _context.YoutubeContas.Add(conta);
        }
        else
        {
            conta.DtAtualizacao = DateTime.UtcNow;
        }

        conta.Ativo = true;
        if (conta.CanalId != canal.Id)
        {
            // Outro canal: o agendamento de relatórios é do canal antigo
            conta.ReportingJobId = null;
            conta.DtUltimoRelatorio = null;
        }
        conta.CanalId = canal.Id;
        conta.CanalTitulo = canal.Titulo;
        conta.CanalHandle = canal.Handle;
        conta.CanalThumbnail = canal.Thumbnail;
        conta.Inscritos = canal.Inscritos;
        conta.DtInscritos = DateTime.UtcNow;
        conta.RefreshTokenProtegido = _protecao.Proteger(tokens.RefreshToken);
        conta.UsuarioConectouId = estado.UsuarioId;

        await _context.SaveChangesAsync(ct);
        _logger.LogInformation("Canal {CanalId} conectado ao projeto {ProjetoId}", canal.Id, estado.ProjetoId);

        return estado.ProjetoId;
    }

    /// <summary>Remove o acesso ao canal. Os vídeos e o histórico continuam guardados.</summary>
    public async Task DesconectarAsync(Guid projetoId, CancellationToken ct)
    {
        var conta = await _context.YoutubeContas.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.ProjetoId == projetoId, ct)
            ?? throw new YoutubeRegraException("Este projeto não tem conta do YouTube conectada.");

        var refresh = _protecao.Desproteger(conta.RefreshTokenProtegido);
        if (refresh is not null)
        {
            await _api.RevogarAsync(refresh, ct);
        }

        _context.YoutubeContas.Remove(conta);
        await _context.SaveChangesAsync(ct);
    }

    // =========================================================================
    // VÍDEOS
    // =========================================================================

    public async Task<List<YoutubeVideoDTO>> ListarVideosAsync(Guid projetoId, bool? shorts)
    {
        var canalId = await _context.YoutubeContas.AsNoTracking()
            .Where(c => c.ProjetoId == projetoId)
            .Select(c => c.CanalId)
            .FirstOrDefaultAsync();

        var query = VideosDoCanal(projetoId, canalId);
        if (shorts.HasValue)
        {
            query = query.Where(v => v.EhShort == shorts.Value);
        }

        var dados = await query
            .OrderByDescending(v => v.DtPostagem)
            .Select(v => new
            {
                Video = v,
                Metrica = v.Metricas.OrderByDescending(m => m.DtColeta).FirstOrDefault()
            })
            .ToListAsync();

        return dados.Select(d => Mapear(d.Video, d.Metrica)).ToList();
    }

    /// <summary>Todas as coletas de um vídeo, da mais nova para a mais antiga.</summary>
    public async Task<List<YoutubeVideoDTO>?> HistoricoAsync(Guid projetoId, Guid videoId)
    {
        var video = await _context.YoutubeVideos.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == videoId && v.ProjetoId == projetoId);

        if (video is null)
        {
            return null;
        }

        var metricas = await _context.YoutubeVideoMetricas.AsNoTracking()
            .Where(m => m.YoutubeVideoId == videoId)
            .OrderByDescending(m => m.DtColeta)
            .ToListAsync();

        return metricas.Select(m => Mapear(video, m)).ToList();
    }

    /// <summary>
    /// As últimas coletas de todos os vídeos do canal, numa consulta só: um item por coleta,
    /// da mais nova para a mais antiga dentro de cada vídeo.
    /// </summary>
    public async Task<List<YoutubeVideoDTO>> UltimasColetasAsync(Guid projetoId, bool? shorts, int quantidade)
    {
        var canalId = await _context.YoutubeContas.AsNoTracking()
            .Where(c => c.ProjetoId == projetoId)
            .Select(c => c.CanalId)
            .FirstOrDefaultAsync();

        var query = VideosDoCanal(projetoId, canalId);
        if (shorts.HasValue)
        {
            query = query.Where(v => v.EhShort == shorts.Value);
        }

        var dados = await query
            .OrderByDescending(v => v.DtPostagem)
            .Select(v => new
            {
                Video = v,
                Metricas = v.Metricas.OrderByDescending(m => m.DtColeta).Take(quantidade).ToList()
            })
            .ToListAsync();

        return dados.SelectMany(d => d.Metricas.Select(m => Mapear(d.Video, m))).ToList();
    }

    private IQueryable<YoutubeVideo> VideosDoCanal(Guid projetoId, string? canalId)
    {
        var query = _context.YoutubeVideos.AsNoTracking().Where(v => v.ProjetoId == projetoId);
        return canalId is null ? query : query.Where(v => v.CanalId == canalId);
    }

    // =========================================================================
    // SINCRONIZAÇÃO
    // =========================================================================

    public async Task<YoutubeSincronizacaoResultadoDTO> SincronizarAsync(Guid projetoId, Guid usuarioId, CancellationToken ct)
    {
        GarantirConfiguracao();

        var conta = await _context.YoutubeContas.FirstOrDefaultAsync(c => c.ProjetoId == projetoId, ct)
            ?? throw new YoutubeRegraException("Conecte uma conta do YouTube a este projeto antes de buscar os dados.");

        var ultima = await _context.YoutubeSincronizacoes
            .Where(s => s.ProjetoId == projetoId)
            .OrderByDescending(s => s.DtCriacao)
            .Select(s => (DateTime?)s.DtCriacao)
            .FirstOrDefaultAsync(ct);

        var agora = DateTime.UtcNow;
        if (ultima.HasValue && agora - ultima.Value < IntervaloMinimo)
        {
            var minutos = Math.Max(1, (int)(agora - ultima.Value).TotalMinutes);
            var faltam = Math.Max(1, (int)Math.Ceiling((IntervaloMinimo - (agora - ultima.Value)).TotalMinutes));
            throw new YoutubeSincronizacaoRecenteException(
                $"Os dados foram buscados há {minutos} minuto(s). Faz menos de uma hora, então ainda não faz sentido carregar novos dados. Tente de novo em {faltam} minuto(s).",
                ultima.Value);
        }

        var refresh = _protecao.Desproteger(conta.RefreshTokenProtegido)
            ?? throw new YoutubeAcessoRevogadoException("Não foi possível ler o acesso salvo da conta. Conecte a conta do YouTube novamente.");

        var accessToken = await _api.ObterAccessTokenAsync(refresh, ct);

        // Canal: inscritos (só o valor atual) e playlist de uploads
        var canal = await _api.ObterMeuCanalAsync(accessToken, ct)
            ?? throw new YoutubeRegraException("O canal do YouTube não foi encontrado nessa conta.");

        conta.CanalTitulo = canal.Titulo;
        conta.CanalHandle = canal.Handle;
        conta.CanalThumbnail = canal.Thumbnail;
        conta.Inscritos = canal.Inscritos;
        conta.DtInscritos = agora;
        conta.DtAtualizacao = agora;
        conta.CanalId = canal.Id;

        var ids = canal.PlaylistUploads is null
            ? new List<string>()
            : await _api.ListarIdsVideosAsync(accessToken, canal.PlaylistUploads, ct);

        // Só vídeos públicos entram na análise (não listados, privados e agendados ficam fora)
        var todosVideos = await _api.ObterVideosAsync(accessToken, ids, ct);
        var dadosVideos = todosVideos.Where(v => v.Publico).ToList();
        var naoPublicos = todosVideos.Where(v => !v.Publico).Select(v => v.Id).ToHashSet();

        var avisos = new Avisos();
        var coletas = await ColetarMetricasAsync(accessToken, dadosVideos, avisos, ct);

        // Impressões e CTR: só existem nos relatórios diários da Reporting API
        await ImportarRelatoriosAlcanceAsync(conta, accessToken, avisos, ct);
        var alcance = await _context.YoutubeImpressoesDiarias.AsNoTracking()
            .Where(i => i.ProjetoId == projetoId)
            .GroupBy(i => i.VideoId)
            .Select(g => new { VideoId = g.Key, Impressoes = g.Sum(i => i.Impressoes), Cliques = g.Sum(i => i.Cliques) })
            .ToListAsync(ct);

        foreach (var a in alcance)
        {
            if (!coletas.TryGetValue(a.VideoId, out var c)) continue;
            c.Impressoes = a.Impressoes;
            c.TaxaCliques = a.Impressoes > 0 ? a.Cliques / a.Impressoes * 100 : null;
        }

        // Grava: vídeo novo é adicionado, vídeo existente só é atualizado; métricas viram histórico
        var sincronizacao = new YoutubeSincronizacao
        {
            ProjetoId = projetoId,
            UsuarioId = usuarioId,
            DtCriacao = agora
        };
        _context.YoutubeSincronizacoes.Add(sincronizacao);

        var existentes = await _context.YoutubeVideos.IgnoreQueryFilters()
            .Where(v => v.ProjetoId == projetoId)
            .ToDictionaryAsync(v => v.VideoId, ct);

        // Vídeo que deixou de ser público (ou que entrou antes desta regra) sai da lista; o histórico fica guardado
        var ocultados = 0;
        foreach (var video in existentes.Values.Where(v => v.Ativo && naoPublicos.Contains(v.VideoId)))
        {
            video.Ativo = false;
            video.DtAtualizacao = agora;
            ocultados++;
        }

        foreach (var dados in dadosVideos)
        {
            var coleta = coletas[dados.Id];

            if (!existentes.TryGetValue(dados.Id, out var video))
            {
                video = new YoutubeVideo { ProjetoId = projetoId, VideoId = dados.Id, DtCriacao = agora };
                _context.YoutubeVideos.Add(video);
                sincronizacao.VideosNovos++;
            }
            else
            {
                video.DtAtualizacao = agora;
                sincronizacao.VideosAtualizados++;
            }

            video.Ativo = true;
            video.CanalId = canal.Id;
            video.Titulo = Limitar(dados.Titulo, 300);
            video.Link = coleta.EhShort
                ? $"https://www.youtube.com/shorts/{dados.Id}"
                : $"https://www.youtube.com/watch?v={dados.Id}";
            video.Thumbnail = dados.Thumbnail;
            video.DtPostagem = dados.DtPostagem;
            video.DuracaoSegundos = dados.DuracaoSegundos;
            video.EhShort = coleta.EhShort;
            video.DtUltimaColeta = agora;

            _context.YoutubeVideoMetricas.Add(new YoutubeVideoMetrica
            {
                Video = video,
                Sincronizacao = sincronizacao,
                DtColeta = agora,
                DtCriacao = agora,
                Visualizacoes = coleta.Visualizacoes,
                MinutosExibicao = coleta.MinutosExibicao,
                InscritosGanhos = coleta.InscritosGanhos,
                Impressoes = coleta.Impressoes,
                TaxaCliques = coleta.TaxaCliques,
                DuracaoMediaSegundos = coleta.DuracaoMediaSegundos,
                PorcentagemMediaVisualizada = coleta.PorcentagemMediaVisualizada,
                RetencaoTotal = coleta.RetencaoTotal,
                Retencao30s = coleta.Retencao30s,
                OrigensTrafego = SerializarTop(coleta.OrigensTrafego),
                Dispositivos = SerializarTop(coleta.Dispositivos),
                VisualizacoesEngajadas = coleta.VisualizacoesEngajadas,
                PercentualContinuaram = coleta.EhShort ? coleta.PercentualContinuaram : null
            });
        }

        sincronizacao.Avisos = avisos.Texto();
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "YouTube sincronizado: projeto {ProjetoId}, {Novos} novos, {Atualizados} atualizados",
            projetoId, sincronizacao.VideosNovos, sincronizacao.VideosAtualizados);

        return new YoutubeSincronizacaoResultadoDTO
        {
            DtColeta = agora,
            VideosNovos = sincronizacao.VideosNovos,
            VideosAtualizados = sincronizacao.VideosAtualizados,
            VideosNaoPublicosIgnorados = naoPublicos.Count,
            VideosOcultados = ocultados,
            Inscritos = conta.Inscritos,
            Avisos = avisos.Lista()
        };
    }

    /// <summary>Busca no YouTube Analytics os indicadores de cada vídeo (acumulados desde a publicação).</summary>
    private async Task<Dictionary<string, Coleta>> ColetarMetricasAsync(
        string token, List<YoutubeVideoDados> videos, Avisos avisos, CancellationToken ct)
    {
        var coletas = videos.ToDictionary(v => v.Id, v => new Coleta(v.DuracaoSegundos));
        if (videos.Count == 0)
        {
            return coletas;
        }

        var inicio = DateOnly.FromDateTime(videos.Min(v => v.DtPostagem)).AddDays(-1);
        var fim = DateOnly.FromDateTime(DateTime.UtcNow);
        var lotes = videos.Select(v => v.Id).Chunk(200).ToList();

        // 1) Visualizações, horas, inscritos ganhos, duração média e % média vista
        foreach (var lote in lotes)
        {
            var rel = await _api.RelatorioAsync(token, inicio, fim,
                "views,estimatedMinutesWatched,subscribersGained,averageViewDuration,averageViewPercentage",
                dimensoes: "video", filtros: "video==" + string.Join(',', lote), ordenacao: "-views",
                maxResultados: 200, ct: ct);

            foreach (var linha in rel.Linhas)
            {
                if (!coletas.TryGetValue(Texto(linha, rel, "video"), out var c)) continue;
                c.Visualizacoes = (long)Numero(linha, rel, "views");
                c.MinutosExibicao = Numero(linha, rel, "estimatedMinutesWatched");
                c.InscritosGanhos = (long)Numero(linha, rel, "subscribersGained");
                c.DuracaoMediaSegundos = Numero(linha, rel, "averageViewDuration");
                c.PorcentagemMediaVisualizada = Numero(linha, rel, "averageViewPercentage");
            }
        }

        // 3) O que é Short: pelo YouTube Analytics; se não der, pelo link youtube.com/shorts/ID;
        //    se nada funcionar, vídeo de até 3 minutos
        var shorts = new HashSet<string>();
        var shortsPeloAnalytics = false;
        try
        {
            for (var indice = 1; ; indice += 200)
            {
                // creatorContentType é dimensão (não filtro) no relatório de top vídeos:
                // valores LIVE_STREAM, SHORTS, STORY e VIDEO_ON_DEMAND
                var rel = await _api.RelatorioAsync(token, inicio, fim, "views",
                    dimensoes: "video,creatorContentType", ordenacao: "-views",
                    maxResultados: 200, indiceInicial: indice, ct: ct);

                foreach (var linha in rel.Linhas)
                {
                    if (string.Equals(Texto(linha, rel, "creatorContentType"), "SHORTS", StringComparison.OrdinalIgnoreCase))
                    {
                        shorts.Add(Texto(linha, rel, "video"));
                    }
                }

                if (rel.Linhas.Count < 200) break;
            }

            // Se o filtro for ignorado, viria tudo: aí não dá para confiar
            var longoNaLista = shorts.Any(id => coletas.TryGetValue(id, out var c) && c.DuracaoSegundos > DuracaoMaximaShortSegundos);
            shortsPeloAnalytics = !longoNaLista;
        }
        catch (YoutubeApiException ex)
        {
            _logger.LogInformation("Dimensão creatorContentType não aceita ({Erro}); usando o link /shorts/", ex.Message);
        }

        // Quem não foi resolvido pelo Analytics (ou vídeo sem views no período) vai para o link
        var semResposta = 0;
        var pendentes = coletas
            .Where(c => !(shortsPeloAnalytics && c.Value.Visualizacoes > 0))
            // Mais de 3 minutos nunca é Short: nem precisa consultar
            .Where(c => c.Value.DuracaoSegundos is > 0 and <= DuracaoMaximaShortSegundos)
            .Select(c => c.Key)
            .ToList();

        var pelosLinks = new ConcurrentDictionary<string, bool>();
        using (var limiteLink = new SemaphoreSlim(8))
        {
            await Task.WhenAll(pendentes.Select(async id =>
            {
                await limiteLink.WaitAsync(ct);
                try
                {
                    var resultado = await _api.EhShortPeloLinkAsync(id, ct);
                    if (resultado.HasValue) pelosLinks[id] = resultado.Value;
                    else Interlocked.Increment(ref semResposta);
                }
                finally
                {
                    limiteLink.Release();
                }
            }));
        }

        foreach (var (id, c) in coletas)
        {
            if (shortsPeloAnalytics && c.Visualizacoes > 0)
                c.EhShort = shorts.Contains(id);
            else if (pelosLinks.TryGetValue(id, out var ehShort))
                c.EhShort = ehShort;
            else
                c.EhShort = c.DuracaoSegundos is > 0 and <= DuracaoMaximaShortSegundos;
        }

        if (semResposta > 0)
        {
            avisos.Registrar("Identificação de Shorts",
                $"{semResposta} vídeo(s) de até 3 min classificados pela duração (o YouTube não confirmou se são Shorts)");
        }

        // 4) Shorts: visualizações engajadas (continuaram assistindo x deslizaram)
        var idsShorts = coletas.Where(c => c.Value.EhShort).Select(c => c.Key).ToList();
        if (idsShorts.Count > 0)
        {
            await TentarAsync(avisos, "Engajamento dos Shorts (continuaram x ignoraram)", async () =>
            {
                foreach (var lote in idsShorts.Chunk(200))
                {
                    var rel = await _api.RelatorioAsync(token, inicio, fim, "views,engagedViews",
                        dimensoes: "video", filtros: "video==" + string.Join(',', lote), ordenacao: "-views",
                        maxResultados: 200, ct: ct);

                    foreach (var linha in rel.Linhas)
                    {
                        if (!coletas.TryGetValue(Texto(linha, rel, "video"), out var c)) continue;
                        var views = Numero(linha, rel, "views");
                        var engajadas = Numero(linha, rel, "engagedViews");
                        c.VisualizacoesEngajadas = (long)engajadas;
                        c.PercentualContinuaram = views > 0 ? Math.Min(100, engajadas / views * 100) : null;
                    }
                }
            });
        }

        // 5) Por vídeo: origens de tráfego, dispositivos e curva de retenção
        using var limite = new SemaphoreSlim(Math.Max(1, _opcoes.ParalelismoAnalytics));
        var tarefas = coletas
            .Where(c => c.Value.Visualizacoes > 0)
            .Select(async par =>
            {
                await limite.WaitAsync(ct);
                try
                {
                    await ColetarPorVideoAsync(token, inicio, fim, par.Key, par.Value, avisos, ct);
                }
                finally
                {
                    limite.Release();
                }
            });

        await Task.WhenAll(tarefas);

        return coletas;
    }

    private async Task ColetarPorVideoAsync(
        string token, DateOnly inicio, DateOnly fim, string videoId, Coleta c, Avisos avisos, CancellationToken ct)
    {
        var filtro = "video==" + videoId;

        await TentarAsync(avisos, "Origens de tráfego", async () =>
        {
            var rel = await _api.RelatorioAsync(token, inicio, fim, "views",
                dimensoes: "insightTrafficSourceType", filtros: filtro, ordenacao: "-views", ct: ct);
            c.OrigensTrafego = Top3(rel, "insightTrafficSourceType", NomeOrigem);
        });

        await TentarAsync(avisos, "Dispositivos", async () =>
        {
            var rel = await _api.RelatorioAsync(token, inicio, fim, "views",
                dimensoes: "deviceType", filtros: filtro, ordenacao: "-views", ct: ct);
            c.Dispositivos = Top3(rel, "deviceType", NomeDispositivo);
        });

        await TentarAsync(avisos, "Retenção do público", async () =>
        {
            var rel = await _api.RelatorioAsync(token, inicio, fim, "audienceWatchRatio",
                dimensoes: "elapsedVideoTimeRatio", filtros: filtro, ordenacao: "elapsedVideoTimeRatio", ct: ct);

            var curva = rel.Linhas
                .Select(l => (Ponto: Numero(l, rel, "elapsedVideoTimeRatio"), Valor: Numero(l, rel, "audienceWatchRatio")))
                .OrderBy(p => p.Ponto)
                .ToList();

            if (curva.Count == 0) return;

            // Fim do vídeo
            c.RetencaoTotal = curva[^1].Valor * 100;

            // Aos 30 segundos (só faz sentido em vídeo com mais de 30 s)
            if (c.DuracaoSegundos > 30)
            {
                var alvo = 30.0 / c.DuracaoSegundos;
                var ponto = curva.FirstOrDefault(p => p.Ponto >= alvo - 0.0001);
                c.Retencao30s = (ponto == default ? curva[^1] : ponto).Valor * 100;
            }
        });
    }

    // =========================================================================
    // IMPRESSÕES E CTR (YouTube Reporting API)
    // =========================================================================

    private const string RelatorioAlcance = "channel_reach_basic_a1";

    /// <summary>
    /// Garante o agendamento do relatório de alcance do canal e importa os arquivos diários novos
    /// para YoutubeImpressaoDiaria. Um dia que vier de novo (relatório corrigido) é substituído.
    /// </summary>
    private async Task ImportarRelatoriosAlcanceAsync(YoutubeConta conta, string token, Avisos avisos, CancellationToken ct)
    {
        const string categoria = "Impressões e taxa de cliques";

        try
        {
            if (string.IsNullOrEmpty(conta.ReportingJobId))
            {
                var jobs = await _api.ListarJobsAsync(token, ct);
                var job = jobs.FirstOrDefault(j => j.ReportTypeId == RelatorioAlcance)
                    ?? await _api.CriarJobAsync(token, RelatorioAlcance, "cultiva-alcance", ct);

                conta.ReportingJobId = job.Id;
                conta.DtUltimoRelatorio = null;
                await _context.SaveChangesAsync(ct);
            }

            var arquivos = (await _api.ListarArquivosAsync(token, conta.ReportingJobId, conta.DtUltimoRelatorio, ct))
                .OrderBy(a => a.Criacao)
                .ToList();

            var jaTemDados = await _context.YoutubeImpressoesDiarias.AnyAsync(i => i.ProjetoId == conta.ProjetoId, ct);
            if (arquivos.Count == 0)
            {
                if (!jaTemDados)
                {
                    avisos.Registrar(categoria,
                        "relatório diário agendado no YouTube; os primeiros dados aparecem em até 48 horas");
                }
                return;
            }

            foreach (var arquivo in arquivos)
            {
                var csv = await _api.BaixarArquivoAsync(token, arquivo.UrlDownload, ct);
                var linhas = LerCsvAlcance(csv, DateOnly.FromDateTime(arquivo.Inicio));

                // Substitui os dias que vieram neste arquivo
                foreach (var dia in linhas.Select(l => l.Data).Distinct())
                {
                    await _context.YoutubeImpressoesDiarias
                        .Where(i => i.ProjetoId == conta.ProjetoId && i.Data == dia)
                        .ExecuteDeleteAsync(ct);
                }

                _context.YoutubeImpressoesDiarias.AddRange(linhas.Select(l => new YoutubeImpressaoDiaria
                {
                    ProjetoId = conta.ProjetoId,
                    VideoId = l.VideoId,
                    Data = l.Data,
                    Impressoes = l.Impressoes,
                    Cliques = l.Cliques,
                    DtRelatorio = arquivo.Criacao
                }));

                conta.DtUltimoRelatorio = arquivo.Criacao;
                await _context.SaveChangesAsync(ct);
            }

            _logger.LogInformation("Reporting API: {Arquivos} arquivo(s) de alcance importados no projeto {ProjetoId}",
                arquivos.Count, conta.ProjetoId);
        }
        catch (YoutubeApiException ex)
        {
            _logger.LogWarning("Reporting API (alcance): {Erro}", ex.Message);
            avisos.Registrar(categoria, ex.Message);
        }
    }

    private sealed record LinhaAlcance(string VideoId, DateOnly Data, long Impressoes, double Cliques);

    /// <summary>
    /// Lê o CSV do relatório de alcance e soma por vídeo e dia (o relatório pode ter mais de
    /// uma linha por vídeo, uma para cada combinação de outras dimensões).
    /// </summary>
    private static List<LinhaAlcance> LerCsvAlcance(string csv, DateOnly dataPadrao)
    {
        var linhas = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (linhas.Length < 2) return new List<LinhaAlcance>();

        var cabecalho = linhas[0].Split(',').Select(c => c.Trim().Trim('"')).ToList();
        int iVideo = cabecalho.IndexOf("video_id");
        int iData = cabecalho.IndexOf("date");
        int iImpr = cabecalho.IndexOf("video_thumbnail_impressions");
        int iCtr = cabecalho.IndexOf("video_thumbnail_impressions_ctr");
        if (iVideo < 0 || iImpr < 0) return new List<LinhaAlcance>();

        var brutas = new List<(string Video, DateOnly Data, long Impr, double Ctr)>();
        foreach (var linha in linhas.Skip(1))
        {
            var campos = linha.Split(',').Select(c => c.Trim().Trim('"')).ToArray();
            if (campos.Length <= Math.Max(iVideo, iImpr)) continue;

            var data = iData >= 0 && DateOnly.TryParseExact(campos[iData], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d
                : dataPadrao;
            long.TryParse(campos[iImpr], NumberStyles.Float, CultureInfo.InvariantCulture, out var impr);
            double ctr = 0;
            if (iCtr >= 0 && iCtr < campos.Length)
            {
                double.TryParse(campos[iCtr], NumberStyles.Float, CultureInfo.InvariantCulture, out ctr);
            }

            if (!string.IsNullOrEmpty(campos[iVideo]))
            {
                brutas.Add((campos[iVideo], data, impr, ctr));
            }
        }

        // CTR vem em % (ex.: 4,5); se o arquivo inteiro estiver em fração (0,045), converte
        var emPercentual = brutas.Any(b => b.Ctr > 1);
        return brutas
            .GroupBy(b => (b.Video, b.Data))
            .Select(g => new LinhaAlcance(
                g.Key.Video,
                g.Key.Data,
                g.Sum(b => b.Impr),
                g.Sum(b => b.Impr * (emPercentual ? b.Ctr / 100 : b.Ctr))))
            .ToList();
    }

    // =========================================================================
    // APOIO
    // =========================================================================

    private void GarantirConfiguracao()
    {
        if (!_opcoes.Configurado)
        {
            throw new YoutubeRegraException(
                "A integração com o YouTube não está configurada na API (YouTube:ClientId, YouTube:ClientSecret e YouTube:RedirectUri).");
        }
    }

    private async Task TentarAsync(Avisos avisos, string categoria, Func<Task> acao)
    {
        try
        {
            await acao();
        }
        catch (YoutubeApiException ex)
        {
            _logger.LogWarning("YouTube Analytics - {Categoria}: {Erro}", categoria, ex.Message);
            avisos.Registrar(categoria, ex.Message);
        }
    }

    private static List<YoutubeParticipacaoDTO> Top3(YoutubeRelatorio rel, string dimensao, Func<string, string> nome)
    {
        var linhas = rel.Linhas
            .Select(l => (Chave: Texto(l, rel, dimensao), Views: Numero(l, rel, "views")))
            .ToList();

        var total = linhas.Sum(l => l.Views);
        if (total <= 0) return new List<YoutubeParticipacaoDTO>();

        return linhas
            .OrderByDescending(l => l.Views)
            .Take(3)
            .Select(l => new YoutubeParticipacaoDTO { Nome = nome(l.Chave), Percentual = Math.Round(l.Views / total * 100, 1) })
            .ToList();
    }

    private static string Texto(JsonElement[] linha, YoutubeRelatorio rel, string coluna)
    {
        var i = rel.Indice(coluna);
        return i < 0 ? string.Empty : linha[i].ValueKind == JsonValueKind.String ? linha[i].GetString() ?? "" : linha[i].ToString();
    }

    private static double Numero(JsonElement[] linha, YoutubeRelatorio rel, string coluna)
    {
        var i = rel.Indice(coluna);
        if (i < 0) return 0;
        var valor = linha[i];
        return valor.ValueKind switch
        {
            JsonValueKind.Number => valor.GetDouble(),
            JsonValueKind.String when double.TryParse(valor.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) => n,
            _ => 0
        };
    }

    private static string? SerializarTop(List<YoutubeParticipacaoDTO>? lista)
        => lista is null || lista.Count == 0 ? null : JsonSerializer.Serialize(lista, Json);

    private static List<YoutubeParticipacaoDTO> LerTop(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<YoutubeParticipacaoDTO>();
        try { return JsonSerializer.Deserialize<List<YoutubeParticipacaoDTO>>(json, Json) ?? new(); }
        catch (JsonException) { return new List<YoutubeParticipacaoDTO>(); }
    }

    private static List<string> SepararAvisos(string? avisos)
        => string.IsNullOrWhiteSpace(avisos)
            ? new List<string>()
            : avisos.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static string Limitar(string texto, int tamanho) => texto.Length <= tamanho ? texto : texto[..tamanho];

    private static YoutubeVideoDTO Mapear(YoutubeVideo v, YoutubeVideoMetrica? m) => new()
    {
        Id = v.Id,
        VideoId = v.VideoId,
        Titulo = v.Titulo,
        Link = v.Link,
        Thumbnail = v.Thumbnail,
        DtPostagem = v.DtPostagem,
        DuracaoSegundos = v.DuracaoSegundos,
        EhShort = v.EhShort,
        DtColeta = m?.DtColeta,
        Visualizacoes = m?.Visualizacoes,
        HorasExibicao = m is null ? null : Math.Round(m.MinutosExibicao / 60, 1),
        InscritosGanhos = m?.InscritosGanhos,
        Impressoes = m?.Impressoes,
        TaxaCliques = Arredondar(m?.TaxaCliques),
        DuracaoMediaSegundos = Arredondar(m?.DuracaoMediaSegundos, 0),
        PorcentagemMediaVisualizada = Arredondar(m?.PorcentagemMediaVisualizada),
        RetencaoTotal = Arredondar(m?.RetencaoTotal),
        Retencao30s = Arredondar(m?.Retencao30s),
        OrigensTrafego = LerTop(m?.OrigensTrafego),
        Dispositivos = LerTop(m?.Dispositivos),
        VisualizacoesEngajadas = m?.VisualizacoesEngajadas,
        PercentualContinuaram = Arredondar(m?.PercentualContinuaram),
        PercentualIgnoraram = m?.PercentualContinuaram is double p ? Math.Round(100 - p, 1) : null
    };

    private static double? Arredondar(double? valor, int casas = 1) => valor is null ? null : Math.Round(valor.Value, casas);

    private static string NomeOrigem(string chave) => chave switch
    {
        "YT_SEARCH" => "Pesquisa do YouTube",
        "RELATED_VIDEO" => "Vídeos sugeridos",
        "BROWSE" => "Recursos de navegação",
        "SHORTS" => "Feed do Shorts",
        "EXT_URL" => "Externo",
        "NO_LINK_OTHER" => "Direto ou desconhecido",
        "NO_LINK_EMBEDDED" => "Incorporado",
        "PLAYLIST" => "Playlists",
        "YT_PLAYLIST_PAGE" => "Página da playlist",
        "YT_CHANNEL" => "Páginas do canal",
        "YT_OTHER_PAGE" => "Outros recursos do YouTube",
        "NOTIFICATION" => "Notificações",
        "SUBSCRIBER" => "Inscrições",
        "END_SCREEN" => "Telas finais",
        "ANNOTATION" => "Cards e anotações",
        "CAMPAIGN_CARD" => "Cards de campanha",
        "HASHTAGS" => "Hashtags",
        "SOUND_PAGE" => "Página de áudio",
        "ADVERTISING" => "Publicidade",
        "PROMOTED" => "Promoção do YouTube",
        "LIVE_REDIRECT" => "Redirecionamento de live",
        "VIDEO_REMIXES" => "Remixes",
        "SHORTS_CONTENT_LINKS" => "Links em Shorts",
        "IMMERSIVE_LIVE" => "Live imersiva",
        "PRODUCT_PAGE" => "Página de produto",
        "YT_RELATED" => "Vídeos sugeridos",
        _ => chave
    };

    private static string NomeDispositivo(string chave) => chave switch
    {
        "MOBILE" => "Celular",
        "DESKTOP" => "Computador",
        "TABLET" => "Tablet",
        "TV" => "TV",
        "GAME_CONSOLE" => "Console",
        "UNKNOWN_PLATFORM" => "Desconhecido",
        _ => chave
    };

    /// <summary>Números de um vídeo durante a coleta (antes de gravar).</summary>
    private sealed class Coleta(int duracaoSegundos)
    {
        public int DuracaoSegundos { get; } = duracaoSegundos;
        public bool EhShort { get; set; }
        public long Visualizacoes { get; set; }
        public double MinutosExibicao { get; set; }
        public long InscritosGanhos { get; set; }
        public long? Impressoes { get; set; }
        public double? TaxaCliques { get; set; }
        public double? DuracaoMediaSegundos { get; set; }
        public double? PorcentagemMediaVisualizada { get; set; }
        public double? RetencaoTotal { get; set; }
        public double? Retencao30s { get; set; }
        public List<YoutubeParticipacaoDTO>? OrigensTrafego { get; set; }
        public List<YoutubeParticipacaoDTO>? Dispositivos { get; set; }
        public long? VisualizacoesEngajadas { get; set; }
        public double? PercentualContinuaram { get; set; }
    }

    /// <summary>Falhas parciais da coleta, agrupadas por tipo de dado (várias tarefas em paralelo).</summary>
    private sealed class Avisos
    {
        private readonly ConcurrentDictionary<string, (int Vezes, string Erro)> _itens = new();

        public void Registrar(string categoria, string erro)
            => _itens.AddOrUpdate(categoria, (1, erro), (_, atual) => (atual.Vezes + 1, atual.Erro));

        public List<string> Lista()
            => _itens
                .OrderBy(i => i.Key)
                .Select(i => i.Value.Vezes > 1
                    ? $"{i.Key}: não disponível em {i.Value.Vezes} consulta(s) ({i.Value.Erro})"
                    : $"{i.Key}: não disponível ({i.Value.Erro})")
                .ToList();

        public string? Texto()
        {
            var lista = Lista();
            if (lista.Count == 0) return null;
            var texto = string.Join('\n', lista);
            return texto.Length > 4000 ? texto[..4000] : texto;
        }
    }
}
