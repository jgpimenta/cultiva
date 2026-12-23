using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Transcrição do áudio do vídeo, feita pelo agente no PC do usuário (Whisper). Uma por vídeo.</summary>
public class StudioTranscricao : BaseEntity
{
    public Guid ProducaoId { get; set; }
    public StudioProducao Producao { get; set; } = null!;

    /// <summary>Pasta ou arquivo informado pelo usuário (no PC do agente).</summary>
    public string Caminho { get; set; } = string.Empty;

    /// <summary>Arquivo que foi transcrito.</summary>
    public string? Arquivo { get; set; }

    public StudioTranscricaoStatus Status { get; set; } = StudioTranscricaoStatus.Pendente;
    public decimal DuracaoSeg { get; set; }

    /// <summary>[{"i":0.0,"f":3.2,"t":"Você sabia que..."}, ...]</summary>
    public string? SegmentosJson { get; set; }

    public DateTime? DtTranscricao { get; set; }
}
