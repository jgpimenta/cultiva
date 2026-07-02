using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class Usuario : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string NomeSocial { get; set; } = string.Empty;
    public string CPF { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public bool EmailConfirmado { get; set; } = false;

    public string? PasswordHash { get; set; } // Pode ser nulo para logins externos
    public bool IsLoginExterno { get; set; } = false; // Indica se o login é externo (Google, etc.)

    public string? Departamento { get; set; }
    public string? Cargo { get; set; }
    public string? RG { get; set; }
    public string? OrgaoEmissor { get; set; }
    public string? Celular { get; set; }
    public string? Whatsapp { get; set; }
    public string? GoogleId { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }
    public string? Linkedin { get; set; }
    public string? AvatarUrl { get; set; }
    public TipoUsuario TipoUsuario { get; set; } = TipoUsuario.Produtor;
    public Genero Genero { get; set; }
    public Guid? EmpresaId { get; set; }

    // Navegação
    public Empresa? Empresa { get; set; }
    public ICollection<ProjetoUsuario> ProjetoUsuarios { get; set; } = new List<ProjetoUsuario>();
    public ICollection<ProjetoAtividade> ResponsavelAtividades { get; set; } = new List<ProjetoAtividade>();
    public ICollection<RegistroLogin> UsuariosLogins { get; set; } = new List<RegistroLogin>();
}
