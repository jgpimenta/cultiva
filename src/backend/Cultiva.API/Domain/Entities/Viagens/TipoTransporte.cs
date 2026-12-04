namespace Cultiva.API.Domain.Entities.Viagens;

// =============================================================================
// CATÁLOGOS
// PK int fixa (valores do script SQL). Não herdam BaseEntity.
// =============================================================================

public class TipoTransporte
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;
}
