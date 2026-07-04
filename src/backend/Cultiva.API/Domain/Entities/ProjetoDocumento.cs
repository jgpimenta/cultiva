using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjetoDocumento : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string BlobUrl { get; set; } = string.Empty;    // URL no Azure Blob Storage
    public TipoDocumento Tipo { get; set; }
    public DateTime DataUpload { get; set; } = DateTime.UtcNow;
    public long TamanhoArquivo { get; set; }
    public string? TextoExtraidoIA { get; set; }           // texto extraído pela IA
    public string? AnaliseIA { get; set; }                // análise gerada pelo GPT
    public bool ProcessadoIA { get; set; } = false;
    public Guid ProjetoId { get; set; }
    public Guid UsuarioId { get; set; }

    // Navegação
    public Projeto Projeto { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
