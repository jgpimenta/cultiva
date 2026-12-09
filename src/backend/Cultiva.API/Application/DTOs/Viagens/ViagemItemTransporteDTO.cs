namespace Cultiva.API.Application.DTOs.Viagens;

using System.ComponentModel.DataAnnotations;

public class ViagemItemTransporteRequestDTO
{
    [Required(ErrorMessage = "O tipo de transporte é obrigatório.")]
    public int TipoTransporteId { get; set; }

    /// <summary>Pode ficar vazio (ex.: transporte urbano, que não tem origem e destino).</summary>
    [StringLength(150)]
    public string? Origem { get; set; }

    /// <summary>Pode ficar vazio (ex.: transporte urbano).</summary>
    [StringLength(150)]
    public string? Destino { get; set; }

    public DateTimeOffset? DataHoraSaida { get; set; }
    public DateTimeOffset? DataHoraChegada { get; set; }

    /// <summary>Duração informada no site de busca (digitada).</summary>
    public int? TempoViagemMinutos { get; set; }
}

public class ViagemItemTransporteResponseDTO
{
    public int TipoTransporteId { get; set; }
    public string TipoTransporteNome { get; set; } = string.Empty;
    public string Origem { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTimeOffset? DataHoraSaida { get; set; }
    public DateTimeOffset? DataHoraChegada { get; set; }
    public int? TempoViagemMinutos { get; set; }
}
