using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Um vídeo longo ou short produzido a partir de uma ideia.</summary>
public class StudioVideo : BaseEntity
{
    public Guid IdeiaId { get; set; }
    public StudioIdeia Ideia { get; set; } = null!;

    public StudioVideoTipo Tipo { get; set; }

    /// <summary>Short cortado de um vídeo longo da mesma ideia.</summary>
    public Guid? VideoOrigemId { get; set; }
    public StudioVideo? VideoOrigem { get; set; }

    /// <summary>Título de trabalho (o título final do YouTube vem depois).</summary>
    public string Titulo { get; set; } = string.Empty;

    public StudioVideoStatus Status { get; set; } = StudioVideoStatus.Planejamento;
    public DateOnly? DataGravacao { get; set; }
    public StudioProporcao Proporcao { get; set; }
    public bool NormalizarVolume { get; set; } = true;

    // Roteiro em blocos (escrito à mão ou vindo da IA, sempre editável)
    public string? RoteiroHook { get; set; }
    public string? RoteiroDesenvolvimento { get; set; }
    public string? RoteiroCta { get; set; }
    public string? RoteiroFinalizacao { get; set; }
    public string? RoteiroNotas { get; set; }
    public bool RoteiroGeradoPorIa { get; set; }
    public string? RoteiroInstrucoes { get; set; }

    public ICollection<StudioVideo> Shorts { get; set; } = new List<StudioVideo>();
    public ICollection<StudioSequenciaItem> Sequencia { get; set; } = new List<StudioSequenciaItem>();
}
