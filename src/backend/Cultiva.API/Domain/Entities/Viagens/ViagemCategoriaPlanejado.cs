namespace Cultiva.API.Domain.Entities.Viagens;

// =============================================================================
// ORÇAMENTO DA VIAGEM
// Quanto o usuário planeja gastar em cada categoria (em BRL).
// =============================================================================

public class ViagemCategoriaPlanejado
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ViagemProjetoId { get; set; }
    public ViagemProjeto Projeto { get; set; } = null!;

    public int ViagemCategoriaId { get; set; }
    public ViagemCategoria Categoria { get; set; } = null!;

    /// <summary>Valor planejado em BRL.</summary>
    public decimal ValorPlanejado { get; set; }
}
