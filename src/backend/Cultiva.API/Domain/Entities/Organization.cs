namespace Cultiva.API.Domain.Entities;

public class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Website { get; set; }
    public string? LogoUrl { get; set; }
    public string? CNPJ { get; set; }

    // Navegação
    public ICollection<User> Members { get; set; } = new List<User>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
