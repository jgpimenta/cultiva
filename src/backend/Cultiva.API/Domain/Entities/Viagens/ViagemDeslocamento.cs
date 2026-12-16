namespace Cultiva.API.Domain.Entities.Viagens;

/// <summary>
/// Deslocamento do roteiro (entre cidades ou dentro delas).
/// Fica na mesma sequência das cidades: a Ordem é compartilhada com ViagemCidade.
/// Horários são locais (sem fuso), como aparecem na passagem.
/// </summary>
public class ViagemDeslocamento : BaseEntity
{
    public Guid ViagemProjetoId { get; set; }
    public ViagemProjeto Projeto { get; set; } = null!;

    public int TipoTransporteId { get; set; }
    public TipoTransporte? Tipo { get; set; }

    public string LocalSaida { get; set; } = string.Empty;
    public string LocalChegada { get; set; } = string.Empty;
    public DateTime? DataHoraSaida { get; set; }
    public DateTime? DataHoraChegada { get; set; }

    public int Ordem { get; set; }
    public string? Observacoes { get; set; }
}
