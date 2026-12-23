using System.Text.Json;
using Cultiva.API.Application.DTOs.Youtube;
using Cultiva.API.Domain.Entities.Youtube;
using Cultiva.API.Infrastructure.Data.Context;
using Cultiva.API.Infrastructure.ExternalServices.Youtube;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Youtube;

/// <summary>
/// Canais do YouTube de terceiros: cadastro pelo nome/@handle/link e coleta manual dos dados
/// públicos (inscritos, vídeos, data de criação e os 5 vídeos mais vistos). Cada coleta vira
/// um registro novo, formando o histórico. Cada usuário vê só os canais que cadastrou
/// (o administrador vê todos).
/// </summary>
public class YoutubeCanalPublicoService
{
    private const int QuantidadeTopVideos = 5;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly CultivaDbContext _db;
    private readonly YoutubeDadosPublicosClient _api;

    public YoutubeCanalPublicoService(CultivaDbContext db, YoutubeDadosPublicosClient api)
    {
        _db = db;
        _api = api;
    }

    public async Task<List<YoutubeCanalPublicoDTO>> ListarAsync(Guid usuarioId, bool administrador)
    {
        var canais = await Visiveis(usuarioId, administrador)
            .AsNoTracking()
            .OrderBy(c => c.Titulo)
            .Select(c => new
            {
                Canal = c,
                Total = c.Coletas.Count,
                Ultima = c.Coletas.OrderByDescending(x => x.DtColeta).FirstOrDefault()
            })
            .ToListAsync();

        var idsUltimas = canais.Where(c => c.Ultima != null).Select(c => c.Ultima!.Id).ToList();
        var tops = await _db.YoutubeCanaisPublicosTopVideos.AsNoTracking()
            .Where(v => idsUltimas.Contains(v.YoutubeCanalPublicoColetaId))
            .ToListAsync();

        return canais.Select(c =>
        {
            var dto = ParaDto(c.Canal);
            dto.TotalColetas = c.Total;
            if (c.Ultima is not null)
            {
                c.Ultima.TopVideos = tops.Where(t => t.YoutubeCanalPublicoColetaId == c.Ultima.Id).ToList();
                dto.UltimaColeta = ParaDto(c.Ultima);
            }
            return dto;
        }).ToList();
    }

    /// <summary>Localiza o canal no YouTube, cadastra e já faz a primeira coleta.</summary>
    public async Task<YoutubeCanalPublicoDTO> CadastrarAsync(string entrada, Guid usuarioId, CancellationToken ct)
    {
        GarantirConfigurado();
        if (string.IsNullOrWhiteSpace(entrada))
        {
            throw new YoutubeRegraException("Informe o nome, @handle ou link do canal.");
        }

        var dados = await _api.LocalizarCanalAsync(entrada, ct)
            ?? throw new YoutubeRegraException($"Nenhum canal do YouTube encontrado para \"{entrada.Trim()}\".");

        if (await _db.YoutubeCanaisPublicos.AnyAsync(c => c.UsuarioId == usuarioId && c.CanalId == dados.Id, ct))
        {
            throw new YoutubeRegraException($"O canal \"{dados.Titulo}\" já está na sua lista.");
        }

        var canal = new YoutubeCanalPublico { UsuarioId = usuarioId, CanalId = dados.Id };
        AtualizarCanal(canal, dados);
        _db.YoutubeCanaisPublicos.Add(canal);

        var coleta = await MontarColetaAsync(canal, dados, ct);
        await _db.SaveChangesAsync(ct);

        var dto = ParaDto(canal);
        dto.TotalColetas = 1;
        dto.UltimaColeta = ParaDto(coleta);
        return dto;
    }

    /// <summary>Busca os dados atuais do canal e grava uma nova coleta no histórico.</summary>
    public async Task<YoutubeCanalPublicoColetaDTO?> ColetarAsync(Guid id, Guid usuarioId, bool administrador, CancellationToken ct)
    {
        GarantirConfigurado();
        var canal = await Visiveis(usuarioId, administrador).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (canal is null) return null;

        var dados = await _api.ObterCanalPorIdAsync(canal.CanalId, ct)
            ?? throw new YoutubeRegraException("O canal não foi encontrado no YouTube (pode ter sido removido ou ficado privado).");

        AtualizarCanal(canal, dados);
        canal.DtAtualizacao = DateTime.UtcNow;
        var coleta = await MontarColetaAsync(canal, dados, ct);
        await _db.SaveChangesAsync(ct);

        return ParaDto(coleta);
    }

    /// <summary>Histórico de coletas, mais recentes primeiro.</summary>
    public async Task<List<YoutubeCanalPublicoColetaDTO>?> HistoricoAsync(Guid id, Guid usuarioId, bool administrador)
    {
        if (!await Visiveis(usuarioId, administrador).AnyAsync(c => c.Id == id)) return null;

        var coletas = await _db.YoutubeCanaisPublicosColetas.AsNoTracking()
            .Where(c => c.YoutubeCanalPublicoId == id)
            .Include(c => c.TopVideos)
            .OrderByDescending(c => c.DtColeta)
            .ToListAsync();

        return coletas.Select(ParaDto).ToList();
    }

    /// <summary>Tira o canal da lista (exclusão lógica; o histórico fica guardado).</summary>
    public async Task<bool> RemoverAsync(Guid id, Guid usuarioId, bool administrador)
    {
        var canal = await Visiveis(usuarioId, administrador).FirstOrDefaultAsync(c => c.Id == id);
        if (canal is null) return false;

        canal.Ativo = false;
        canal.DtAtualizacao = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    // ─── Apoio ────────────────────────────────────────────────────────────────

    private IQueryable<YoutubeCanalPublico> Visiveis(Guid usuarioId, bool administrador)
        => administrador
            ? _db.YoutubeCanaisPublicos
            : _db.YoutubeCanaisPublicos.Where(c => c.UsuarioId == usuarioId);

    private void GarantirConfigurado()
    {
        if (!_api.Configurado)
        {
            throw new YoutubeRegraException(
                "A chave da YouTube Data API não está configurada na API (YouTube:ApiKey).");
        }
    }

    private static void AtualizarCanal(YoutubeCanalPublico canal, YoutubeCanalPublicoDados dados)
    {
        canal.Titulo = Cortar(dados.Titulo, 200);
        canal.Handle = dados.Handle;
        canal.Thumbnail = dados.Thumbnail;
        canal.DtCriacaoCanal = dados.DtCriacao;
    }

    private async Task<YoutubeCanalPublicoColeta> MontarColetaAsync(
        YoutubeCanalPublico canal, YoutubeCanalPublicoDados dados, CancellationToken ct)
    {
        var videos = dados.PlaylistUploads is null
            ? new List<YoutubeVideoPublicoDados>()
            : await _api.ListarVideosClassificadosAsync(dados.Id, dados.PlaylistUploads, ct);

        var agora = DateTime.UtcNow;
        var coleta = new YoutubeCanalPublicoColeta
        {
            YoutubeCanalPublicoId = canal.Id,
            DtColeta = agora,
            Inscritos = dados.Inscritos,
            VideosPublicados = dados.VideosPublicados,
            TotalVideos = videos.Count,
            TopVideos = Top(videos, shorts: false).Concat(Top(videos, shorts: true)).ToList()
        };

        AplicarMetricas(coleta, videos, agora, incluirVisualizacoes: true);
        _db.YoutubeCanaisPublicosColetas.Add(coleta);
        return coleta;
    }

    private static IEnumerable<YoutubeCanalPublicoTopVideo> Top(List<YoutubeVideoPublicoDados> videos, bool shorts)
        => videos
            .Where(v => v.Short == shorts)
            .OrderByDescending(v => v.Visualizacoes)
            .Take(QuantidadeTopVideos)
            .Select((v, i) => new YoutubeCanalPublicoTopVideo
            {
                Posicao = i + 1,
                Short = shorts,
                VideoId = v.Id,
                Titulo = Cortar(v.Titulo, 300),
                Thumbnail = v.Thumbnail,
                DtPublicacao = v.DtPublicacao,
                Visualizacoes = v.Visualizacoes
            });

    /// <summary>
    /// Grava na coleta a quantidade e as métricas de publicação de longos e de Shorts,
    /// considerando só os vídeos publicados até <paramref name="referenciaUtc"/>.
    /// </summary>
    public static void AplicarMetricas(
        YoutubeCanalPublicoColeta coleta, IReadOnlyCollection<YoutubeVideoPublicoDados> videos, DateTime referenciaUtc, bool incluirVisualizacoes)
    {
        var ate = videos.Where(v => v.DtPublicacao <= referenciaUtc).ToList();
        coleta.TotalLongos = ate.Count(v => !v.Short);
        coleta.TotalShorts = ate.Count(v => v.Short);
        coleta.MetricasLongosJson = JsonSerializer.Serialize(
            YoutubeCanalMetricas.Calcular(ate.Where(v => !v.Short), referenciaUtc, incluirVisualizacoes), Json);
        coleta.MetricasShortsJson = JsonSerializer.Serialize(
            YoutubeCanalMetricas.Calcular(ate.Where(v => v.Short), referenciaUtc, incluirVisualizacoes), Json);
    }

    /// <summary>
    /// Lê as métricas gravadas. Valor em formato antigo (lista, de antes da separação longos/Shorts)
    /// ou inválido vira nulo: a tela pede uma nova coleta em vez de quebrar a lista inteira.
    /// </summary>
    private static YoutubeMetricasPublicacao? LerMetricas(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith('{')) return null;

        try
        {
            return JsonSerializer.Deserialize<YoutubeMetricasPublicacao>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Cortar(string texto, int max) => texto.Length > max ? texto[..max] : texto;

    private static YoutubeCanalPublicoDTO ParaDto(YoutubeCanalPublico c) => new()
    {
        Id = c.Id,
        CanalId = c.CanalId,
        Titulo = c.Titulo,
        Handle = c.Handle,
        Thumbnail = c.Thumbnail,
        Link = c.Handle is not null ? $"https://www.youtube.com/{c.Handle}" : $"https://www.youtube.com/channel/{c.CanalId}",
        DtCriacaoCanal = c.DtCriacaoCanal
    };

    private static YoutubeCanalPublicoColetaDTO ParaDto(YoutubeCanalPublicoColeta c) => new()
    {
        Id = c.Id,
        DtColeta = c.DtColeta,
        Inscritos = c.Inscritos,
        VideosPublicados = c.VideosPublicados,
        TotalVideos = c.TotalVideos,
        Manual = c.Manual,
        Observacao = c.Observacao,
        Longos = Tipo(c, shorts: false, c.TotalLongos, c.MetricasLongosJson),
        Shorts = Tipo(c, shorts: true, c.TotalShorts, c.MetricasShortsJson)
    };

    private static YoutubeColetaTipoDTO Tipo(YoutubeCanalPublicoColeta c, bool shorts, int? total, string? metricas) => new()
    {
        Total = total,
        Metricas = LerMetricas(metricas),
        TopVideos = c.TopVideos.Where(v => v.Short == shorts).OrderBy(v => v.Posicao).Select(v => new YoutubeCanalPublicoTopVideoDTO
        {
            Posicao = v.Posicao,
            VideoId = v.VideoId,
            Titulo = v.Titulo,
            Thumbnail = v.Thumbnail,
            Link = v.VideoId is null ? null : (shorts ? $"https://www.youtube.com/shorts/{v.VideoId}" : $"https://www.youtube.com/watch?v={v.VideoId}"),
            DtPublicacao = v.DtPublicacao,
            Visualizacoes = v.Visualizacoes
        }).ToList()
    };
}
