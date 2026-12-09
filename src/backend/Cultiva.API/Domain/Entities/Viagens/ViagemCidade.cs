namespace Cultiva.API.Domain.Entities.Viagens;

public class ViagemCidade : BaseEntity
{
    public Guid ViagemProjetoId { get; set; }
    public ViagemProjeto Projeto { get; set; } = null!;

    public string Pais { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public DateOnly DataInicio { get; set; }
    public DateOnly DataFim { get; set; }
    public int Ordem { get; set; }
    public string? Observacoes { get; set; }

    public ICollection<ViagemItem> Itens { get; set; } = new List<ViagemItem>();
}
