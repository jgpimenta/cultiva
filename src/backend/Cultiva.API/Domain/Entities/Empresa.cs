using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class Empresa : BaseEntity
{
    public string RazaoSocial { get; set; } = string.Empty;
    public string NomeFantasia { get; set; } = string.Empty;
    public TipoEmpresa TipoEmpresa { get; set; }
    public string Telefone { get; set; } = string.Empty;
    public string? Whatsapp { get; set; } = string.Empty;
    public string? InscricaoEstadual { get; set; }
    public DateTime? DtConstituicao { get; set; }
    public string? Description { get; set; }
    public string? Site { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }
    public string? Linkedin { get; set; }
    public string? Email { get; set; }
    public string? CNPJ { get; set; }

    // Navegação
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    public ICollection<Project> Projetos { get; set; } = new List<Project>();
}
