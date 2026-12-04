namespace Cultiva.API.Domain.Entities.Viagens;
// =============================================================================
// CATÁLOGOS
// PK int fixa (valores do script SQL). Não herdam BaseEntity.
// =============================================================================

public class Moeda
{
    public const int BrlId = 1; // regra: BRL não é cotada e não precisa de cotação ao comprar

    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;   // ISO 4217
    public string Nome { get; set; } = string.Empty;
    public string Simbolo { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;
}
