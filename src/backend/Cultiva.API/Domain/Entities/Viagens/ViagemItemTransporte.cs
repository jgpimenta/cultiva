namespace Cultiva.API.Domain.Entities.Viagens;

// =============================================================================
// EXTENSÕES 1:1 (PK = FK para ViagemItem)
// Não herdam BaseEntity: o ciclo de vida segue o item pai.
// =============================================================================

public class ViagemItemTransporte
{
    public Guid ViagemItemId { get; set; }
    public ViagemItem Item { get; set; } = null!;

    public int TipoTransporteId { get; set; }
    public TipoTransporte Tipo { get; set; } = null!;

    public string Origem { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTimeOffset? DataHoraSaida { get; set; }
    public DateTimeOffset? DataHoraChegada { get; set; }

    /// <summary>Duração informada no site de busca (digitada, não calculada).</summary>
    public int? TempoViagemMinutos { get; set; }
}