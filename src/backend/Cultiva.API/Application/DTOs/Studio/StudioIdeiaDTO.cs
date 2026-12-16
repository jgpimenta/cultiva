using System.ComponentModel.DataAnnotations;
using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioIdeiaRequestDTO
{
    [Required(ErrorMessage = "O título da ideia é obrigatório.")]
    [StringLength(200, ErrorMessage = "O título não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    public string? Descricao { get; set; }

    [StringLength(200, ErrorMessage = "O local não pode exceder 200 caracteres.")]
    public string? Local { get; set; }

    public StudioFormato Formato { get; set; } = StudioFormato.LongoEShorts;
    public StudioIdeiaStatus Status { get; set; } = StudioIdeiaStatus.Ideia;

    [Range(1, 5, ErrorMessage = "A prioridade vai de 1 a 5.")]
    public byte Prioridade { get; set; } = 3;

    [StringLength(500, ErrorMessage = "As tags não podem exceder 500 caracteres.")]
    public string? Tags { get; set; }

    public string? Notas { get; set; }
}

/// <summary>Só muda o status (arrastar no Kanban).</summary>
public class StudioIdeiaStatusDTO
{
    public StudioIdeiaStatus Status { get; set; }
}

public class StudioIdeiaResponseDTO
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string? Local { get; set; }
    public StudioFormato Formato { get; set; }
    public StudioIdeiaStatus Status { get; set; }
    public byte Prioridade { get; set; }
    public string? Tags { get; set; }
    public string? Notas { get; set; }
    public int TotalLongos { get; set; }
    public int TotalShorts { get; set; }
    public DateTime DtCriacao { get; set; }
    public DateTime? DtAtualizacao { get; set; }

    /// <summary>Preenchido só ao obter uma ideia (detalhe).</summary>
    public List<StudioVideoResumoDTO>? Videos { get; set; }
}
