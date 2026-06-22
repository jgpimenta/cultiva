using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class Usuario : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string CPF { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? GoogleId { get; set; }
    public string? AvatarUrl { get; set; }
    public UserRole TipoUsuario { get; set; } = UserRole.Produtor;
    public Guid? EmpresaId { get; set; }

    // Navegação
    public Empresa? Empresa { get; set; }
    public ICollection<ProjectMember> ProjectMemberships { get; set; } = new List<ProjectMember>();
    public ICollection<ProjectTask> AssignedTasks { get; set; } = new List<ProjectTask>();
}
