using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Uma pasta de gravação importada. Fica na ideia: o material serve ao longo e aos shorts.</summary>
public class StudioGravacao : BaseEntity
{
    public Guid IdeiaId { get; set; }
    public StudioIdeia Ideia { get; set; } = null!;

    /// <summary>Caminho da pasta no PC do agente (ex.: D:\Gravacoes\Sao Benedito).</summary>
    public string CaminhoPasta { get; set; } = string.Empty;

    public StudioGravacaoStatus Status { get; set; } = StudioGravacaoStatus.Pendente;
    public string? Mensagem { get; set; }
    public int TotalClipes { get; set; }
    public decimal DuracaoTotalSeg { get; set; }

    public ICollection<StudioClipe> Clipes { get; set; } = new List<StudioClipe>();
}
