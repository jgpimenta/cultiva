using Cultiva.API.Application.Services.Youtube;

namespace Cultiva.API.Application.DTOs.Youtube;

public class YoutubeCanalPublicoCadastroDTO
{
    /// <summary>Link do canal, @handle, ID (UC...) ou nome.</summary>
    public string Canal { get; set; } = string.Empty;
}

/// <summary>Canal acompanhado, com a coleta mais recente.</summary>
public class YoutubeCanalPublicoDTO
{
    public Guid Id { get; set; }
    public string CanalId { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string? Handle { get; set; }
    public string? Thumbnail { get; set; }
    public string Link { get; set; } = string.Empty;
    public DateTime? DtCriacaoCanal { get; set; }
    public int TotalColetas { get; set; }
    public YoutubeCanalPublicoColetaDTO? UltimaColeta { get; set; }
}

public class YoutubeCanalPublicoColetaDTO
{
    public Guid Id { get; set; }
    public DateTime DtColeta { get; set; }
    public long? Inscritos { get; set; }
    public int? VideosPublicados { get; set; }
    public int? TotalVideos { get; set; }
    public bool Manual { get; set; }
    public string? Observacao { get; set; }

    public YoutubeColetaTipoDTO Longos { get; set; } = new();
    public YoutubeColetaTipoDTO Shorts { get; set; } = new();
}

/// <summary>Dados de um tipo de vídeo (longos ou Shorts) numa coleta.</summary>
public class YoutubeColetaTipoDTO
{
    /// <summary>Vídeos do tipo até a data da coleta. Nulo = não calculado (coleta manual sem a lista).</summary>
    public int? Total { get; set; }

    /// <summary>Nulo = coleta sem a lista de vídeos. Visualizações mensais nulas em coleta manual.</summary>
    public YoutubeMetricasPublicacao? Metricas { get; set; }

    /// <summary>Os 5 mais vistos do tipo (na coleta manual: vídeos anotados).</summary>
    public List<YoutubeCanalPublicoTopVideoDTO> TopVideos { get; set; } = new();
}

public class YoutubeCanalPublicoTopVideoDTO
{
    public int Posicao { get; set; }
    public string? VideoId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public string? Link { get; set; }
    public DateTime? DtPublicacao { get; set; }
    public long Visualizacoes { get; set; }
}
