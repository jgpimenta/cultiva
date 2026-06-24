using Cultiva.API.Domain.Entities;

namespace Cultiva.API.Domain.Entities;

public class Cidade : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string UF { get; set; } = string.Empty;
    public string CodigoIBGE { get; set; } = string.Empty;
    public string Regiao { get; set; } = string.Empty;
    public decimal Area { get; set; }
    public string CampoParaTestar { get; set; } = string.Empty;

    // Navegação reversa — cidades que possuem organizações, projetos e usuários
    public ICollection<IndicadorCidade> Indicadores { get; set; } = new List<IndicadorCidade>();
    public ICollection<Empresa> Empresas { get; set; } = new List<Empresa>();
    public ICollection<Projeto> Projetos { get; set; } = new List<Projeto>();
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}
