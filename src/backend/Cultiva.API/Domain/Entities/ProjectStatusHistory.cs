using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectStatusHistory : BaseEntity
{
    public Guid ProjectId { get; set; }
    public ProjetoStatus FromStatus { get; set; }
    public ProjetoStatus ToStatus { get; set; }
    public string? Comment { get; set; }
    public Guid ChangedById { get; set; }

    // Navegação
    public Project Project { get; set; } = null!;
    public Usuario ChangedBy { get; set; } = null!;
}