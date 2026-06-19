using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectStatusHistory : BaseEntity
{
    public Guid ProjectId { get; set; }
    public ProjectStatus FromStatus { get; set; }
    public ProjectStatus ToStatus { get; set; }
    public string? Comment { get; set; }
    public Guid ChangedById { get; set; }

    // Navegação
    public Project Project { get; set; } = null!;
    public User ChangedBy { get; set; } = null!;
}