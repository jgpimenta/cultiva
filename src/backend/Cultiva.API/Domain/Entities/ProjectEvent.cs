using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectEvent : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TipoEvento Type { get; set; }
    public DateTime EventDate { get; set; }
    public DateTime? EndDate { get; set; }          // para eventos com duração
    public string? Location { get; set; }            // endereço físico ou link (online)
    public bool IsOnline { get; set; } = false;
    public int? ExpectedAudience { get; set; }
    public int? ActualAudience { get; set; }         // preenchido após o evento
    public string? Notes { get; set; }
    public Guid ProjectId { get; set; }
    public Guid CreatedById { get; set; }

    // Navegação
    public Project Project { get; set; } = null!;
    public Usuario CreatedBy { get; set; } = null!;
}
