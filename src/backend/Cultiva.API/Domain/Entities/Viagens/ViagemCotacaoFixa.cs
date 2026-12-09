namespace Cultiva.API.Domain.Entities.Viagens;

// =============================================================================
// COTAÇÃO FIXA DA VIAGEM
// Para viagens que já aconteceram: a taxa informada aqui substitui a cotação
// atual da moeda em todos os cálculos desta viagem.
// =============================================================================

public class ViagemCotacaoFixa
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ViagemProjetoId { get; set; }
    public ViagemProjeto Projeto { get; set; } = null!;

    public int MoedaId { get; set; }
    public Moeda Moeda { get; set; } = null!;

    /// <summary>Quanto vale 1 unidade da moeda em BRL nesta viagem.</summary>
    public decimal Taxa { get; set; }
}
