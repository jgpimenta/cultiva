namespace Cultiva.API.Application.DTOs.Viagens;

using System.ComponentModel.DataAnnotations;

public class ViagemItemHospedagemRequestDTO
{
    [Required(ErrorMessage = "O nome do local é obrigatório.")]
    [StringLength(200)]
    public string NomeLocal { get; set; } = string.Empty;

    [StringLength(400)]
    public string? Endereco { get; set; }

    [StringLength(2048)]
    public string? LinkReserva { get; set; }

    [Required(ErrorMessage = "O check-in é obrigatório.")]
    public DateTimeOffset CheckIn { get; set; }

    [Required(ErrorMessage = "O check-out é obrigatório.")]
    public DateTimeOffset CheckOut { get; set; }
}

public class ViagemItemHospedagemResponseDTO
{
    public string NomeLocal { get; set; } = string.Empty;
    public string? Endereco { get; set; }
    public string? LinkReserva { get; set; }
    public DateTimeOffset CheckIn { get; set; }
    public DateTimeOffset CheckOut { get; set; }
    public int Noites { get; set; }
}
