using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Ponto de partida do Studio: todo vídeo (longo ou short) nasce de uma ideia.</summary>
public class StudioIdeia : BaseEntity
{
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }

    /// <summary>Texto livre. Não depende do módulo de Viagens.</summary>
    public string? Local { get; set; }

    public StudioFormato Formato { get; set; } = StudioFormato.LongoEShorts;
    public StudioIdeiaStatus Status { get; set; } = StudioIdeiaStatus.Ideia;

    /// <summary>1 (baixa) a 5 (alta).</summary>
    public byte Prioridade { get; set; } = 3;

    /// <summary>Separadas por vírgula.</summary>
    public string? Tags { get; set; }

    public string? Notas { get; set; }

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public ICollection<StudioVideo> Videos { get; set; } = new List<StudioVideo>();
    public ICollection<StudioGravacao> Gravacoes { get; set; } = new List<StudioGravacao>();
}
