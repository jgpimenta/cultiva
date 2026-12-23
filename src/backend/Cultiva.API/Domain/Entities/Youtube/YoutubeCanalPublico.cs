namespace Cultiva.API.Domain.Entities.Youtube;

/// <summary>
/// Canal do YouTube de terceiros acompanhado só com dados públicos (YouTube Data API com API key).
/// Cada usuário tem a sua lista; o histórico fica nas coletas.
/// </summary>
public class YoutubeCanalPublico : BaseEntity
{
    public Guid UsuarioId { get; set; }

    /// <summary>ID do canal no YouTube (UC...).</summary>
    public string CanalId { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string? Handle { get; set; }
    public string? Thumbnail { get; set; }

    /// <summary>Data em que o canal foi criado no YouTube.</summary>
    public DateTime? DtCriacaoCanal { get; set; }

    public List<YoutubeCanalPublicoColeta> Coletas { get; set; } = new();
}

/// <summary>Foto dos dados públicos do canal no momento da coleta.</summary>
public class YoutubeCanalPublicoColeta : BaseEntity
{
    public Guid YoutubeCanalPublicoId { get; set; }

    /// <summary>Data/hora (UTC) em que as informações foram coletadas.</summary>
    public DateTime DtColeta { get; set; }

    /// <summary>Inscritos até o dia (o YouTube arredonda). Nulo se o canal oculta o número.</summary>
    public long? Inscritos { get; set; }

    /// <summary>Nulo só em coleta manual sem o dado. Vídeos publicados, segundo a estatística do canal (statistics.videoCount).</summary>
    public int? VideosPublicados { get; set; }

    /// <summary>Total de vídeos públicos contados na playlist de envios do canal até o dia.</summary>
    public int? TotalVideos { get; set; }

    /// <summary>true = registrada à mão (dados anotados manualmente; campos podem faltar).</summary>
    public bool Manual { get; set; }

    /// <summary>Anotações livres sobre a coleta.</summary>
    public string? Observacao { get; set; }

    // ─── Separação por tipo (calculada com a lista de vídeos até a data da coleta) ───

    public int? TotalLongos { get; set; }
    public int? TotalShorts { get; set; }

    /// <summary>JSON das métricas de publicação dos vídeos longos (YoutubeMetricasPublicacao).</summary>
    public string? MetricasLongosJson { get; set; }

    /// <summary>JSON das métricas de publicação dos Shorts (YoutubeMetricasPublicacao).</summary>
    public string? MetricasShortsJson { get; set; }

    public YoutubeCanalPublico Canal { get; set; } = null!;
    public List<YoutubeCanalPublicoTopVideo> TopVideos { get; set; } = new();
}

/// <summary>Um dos 5 vídeos longos ou Shorts com mais visualizações na coleta (na coleta manual: vídeos anotados).</summary>
public class YoutubeCanalPublicoTopVideo : BaseEntity
{
    public Guid YoutubeCanalPublicoColetaId { get; set; }

    /// <summary>1 a 5, dentro do tipo (longos ou Shorts).</summary>
    public int Posicao { get; set; }

    /// <summary>true = Short; false = vídeo longo.</summary>
    public bool Short { get; set; }
    /// <summary>Nulo em coleta manual quando o vídeo não foi localizado no YouTube.</summary>
    public string? VideoId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public DateTime? DtPublicacao { get; set; }
    public long Visualizacoes { get; set; }

    public YoutubeCanalPublicoColeta Coleta { get; set; } = null!;
}
