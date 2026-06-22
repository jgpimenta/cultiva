using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectMember : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ProjetoRole Role { get; set; } = ProjetoRole.Colaborador;

    // Navegação
    public Project Project { get; set; } = null!;
    public Usuario User { get; set; } = null!;
}
