using System.ComponentModel.DataAnnotations;
using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioVideoCriarDTO
{
    public StudioVideoTipo Tipo { get; set; } = StudioVideoTipo.Longo;

    [Required(ErrorMessage = "O título do vídeo é obrigatório.")]
    [StringLength(200, ErrorMessage = "O título não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Só para short: o vídeo longo (da mesma ideia) de onde ele sai.</summary>
    public Guid? VideoOrigemId { get; set; }

    /// <summary>Vazio = horizontal para longo, vertical para short.</summary>
    public StudioProporcao? Proporcao { get; set; }
}

public class StudioVideoAtualizarDTO
{
    [Required(ErrorMessage = "O título do vídeo é obrigatório.")]
    [StringLength(200, ErrorMessage = "O título não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    public StudioVideoStatus Status { get; set; }
    public DateOnly? DataGravacao { get; set; }
    public StudioProporcao Proporcao { get; set; }
    public bool NormalizarVolume { get; set; } = true;
    public Guid? VideoOrigemId { get; set; }

    public string? RoteiroHook { get; set; }
    public string? RoteiroDesenvolvimento { get; set; }
    public string? RoteiroCta { get; set; }
    public string? RoteiroFinalizacao { get; set; }
    public string? RoteiroNotas { get; set; }
    public bool RoteiroGeradoPorIa { get; set; }
    public string? RoteiroInstrucoes { get; set; }
}

/// <summary>Linha da lista de vídeos de uma ideia.</summary>
public class StudioVideoResumoDTO
{
    public Guid Id { get; set; }
    public StudioVideoTipo Tipo { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public StudioVideoStatus Status { get; set; }
    public StudioProporcao Proporcao { get; set; }
    public DateOnly? DataGravacao { get; set; }
    public Guid? VideoOrigemId { get; set; }
    public string? VideoOrigemTitulo { get; set; }
    public bool TemRoteiro { get; set; }
    public DateTime DtCriacao { get; set; }
}

public class StudioVideoResponseDTO : StudioVideoResumoDTO
{
    public Guid IdeiaId { get; set; }
    public string IdeiaTitulo { get; set; } = string.Empty;
    public bool NormalizarVolume { get; set; }

    public string? RoteiroHook { get; set; }
    public string? RoteiroDesenvolvimento { get; set; }
    public string? RoteiroCta { get; set; }
    public string? RoteiroFinalizacao { get; set; }
    public string? RoteiroNotas { get; set; }
    public bool RoteiroGeradoPorIa { get; set; }
    public string? RoteiroInstrucoes { get; set; }

    /// <summary>Vídeos longos da mesma ideia (opções de origem para um short).</summary>
    public List<StudioVideoResumoDTO> LongosDaIdeia { get; set; } = new();
}
