namespace Cultiva.API.Domain.Entities.Viagens;

public class ViagemProjeto : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public ICollection<ViagemCidade> Cidades { get; set; } = new List<ViagemCidade>();
    public ICollection<ViagemItem> Itens { get; set; } = new List<ViagemItem>();
    public ICollection<ViagemDeslocamento> Deslocamentos { get; set; } = new List<ViagemDeslocamento>();

    /// <summary>Taxas fixas por moeda (viagens já realizadas). Vazio = usa as cotações atuais.</summary>
    public ICollection<ViagemCotacaoFixa> CotacoesFixas { get; set; } = new List<ViagemCotacaoFixa>();
}
