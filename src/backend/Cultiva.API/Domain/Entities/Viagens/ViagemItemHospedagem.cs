namespace Cultiva.API.Domain.Entities.Viagens;

// =============================================================================
// EXTENSÕES 1:1 (PK = FK para ViagemItem)
// Não herdam BaseEntity: o ciclo de vida segue o item pai.
// =============================================================================

public class ViagemItemHospedagem
{
    public Guid ViagemItemId { get; set; }
    public ViagemItem Item { get; set; } = null!;

    public string NomeLocal { get; set; } = string.Empty;
    public string? Endereco { get; set; }
    public string? LinkReserva { get; set; }
    public DateTimeOffset CheckIn { get; set; }
    public DateTimeOffset CheckOut { get; set; }
}
