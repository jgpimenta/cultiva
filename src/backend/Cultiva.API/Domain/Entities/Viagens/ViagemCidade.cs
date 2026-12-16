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

    /// <summary>Onde vou ficar nesta cidade (hotel, apartamento). Base para o "como chegar".</summary>
    public string? Endereco { get; set; }

    public ICollection<ViagemItem> Itens { get; set; } = new List<ViagemItem>();

    /// <summary>O que vou fazer na cidade, na ordem escolhida.</summary>
    public ICollection<ViagemCidadeAtividade> Atividades { get; set; } = new List<ViagemCidadeAtividade>();
}
