// =============================================================================
// PROJETO
// =============================================================================

using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Viagens;

public class ViagemProjetoRequestDTO
{
    [Required(ErrorMessage = "O nome do projeto é obrigatório.")]
    [StringLength(150, ErrorMessage = "O nome não pode exceder 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
}

public class ViagemProjetoResponseDTO
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    public int TotalItens { get; set; }
    public DateTime DtCriacao { get; set; }
}
