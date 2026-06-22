using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectDocument : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string BlobUrl { get; set; } = string.Empty;    // URL no Azure Blob Storage
    public TipoDocumento Type { get; set; }
    public long FileSizeBytes { get; set; }
    public string? AiExtractedText { get; set; }           // texto extraído pela IA
    public string? AiInsights { get; set; }                // análise gerada pelo GPT
    public bool IsAiProcessed { get; set; } = false;
    public Guid ProjectId { get; set; }
    public Guid UploadedById { get; set; }

    // Navegação
    public Project Project { get; set; } = null!;
    public Usuario UploadedBy { get; set; } = null!;
}
