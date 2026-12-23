namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Um vídeo em produção: da ideia à publicação, etapa por etapa.</summary>
public class StudioProducao : BaseEntity
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Nome de trabalho (o título final do YouTube fica em YtTitulo).</summary>
    public string Titulo { get; set; } = string.Empty;
    public string? Local { get; set; }

    /// <summary>1 (baixa) a 5 (alta).</summary>
    public byte Prioridade { get; set; } = 3;
    public DateOnly? DataGravacao { get; set; }
    public DateOnly? DataPublicacao { get; set; }
    public bool Arquivada { get; set; }

    // Dados do vídeo no YouTube
    public string? UrlYoutube { get; set; }
    public string? YtTitulo { get; set; }
    public string? YtDescricao { get; set; }

    /// <summary>Um por linha: "00:00 Abertura".</summary>
    public string? YtCapitulos { get; set; }

    /// <summary>Separadas por vírgula.</summary>
    public string? YtTags { get; set; }

    /// <summary>Separadas por espaço: "#praia #santos".</summary>
    public string? YtHashtags { get; set; }
    public string? YtComentarioFixado { get; set; }

    public ICollection<StudioEtapa> Etapas { get; set; } = new List<StudioEtapa>();
    public StudioTranscricao? Transcricao { get; set; }
}
