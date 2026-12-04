namespace Cultiva.API.Application.DTOs.Viagens;

using System.ComponentModel.DataAnnotations;

public class CotacaoRequestDTO
{
    [Required(ErrorMessage = "A moeda é obrigatória.")]
    public int MoedaId { get; set; }

    [Required(ErrorMessage = "A taxa é obrigatória.")]
    public decimal Taxa { get; set; }

    /// <summary>Opcional. Se não informada, usa a data e hora atual.</summary>
    public DateTimeOffset? DataHoraRegistro { get; set; }
}

public class CotacaoResponseDTO
{
    public Guid Id { get; set; }
    public int MoedaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public decimal Taxa { get; set; }
    public DateTimeOffset DataHoraRegistro { get; set; }
}
