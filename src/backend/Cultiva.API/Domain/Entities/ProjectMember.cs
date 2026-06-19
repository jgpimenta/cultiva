using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectMember : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ProjectRole Role { get; set; } = ProjectRole.Collaborator;

    // Navegação
    public Project Project { get; set; } = null!;
    public User User { get; set; } = null!;
}
