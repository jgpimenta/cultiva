// =============================================================================
// ROTEIRO (CIDADES)
// =============================================================================

namespace Cultiva.API.Application.DTOs.Viagens;

using System.ComponentModel.DataAnnotations;

public class ViagemCidadeRequestDTO
{
    [Required(ErrorMessage = "O país é obrigatório.")]
    [StringLength(100)]
    public string Pais { get; set; } = string.Empty;

    [Required(ErrorMessage = "A cidade é obrigatória.")]
    [StringLength(150)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = "A data de início é obrigatória.")]
    public DateOnly DataInicio { get; set; }

    [Required(ErrorMessage = "A data de fim é obrigatória.")]
    public DateOnly DataFim { get; set; }

    public int Ordem { get; set; }
}

public class ViagemCidadeResponseDTO
{
    public Guid Id { get; set; }
    public string Pais { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public DateOnly DataInicio { get; set; }
    public DateOnly DataFim { get; set; }
    public int Ordem { get; set; }
}