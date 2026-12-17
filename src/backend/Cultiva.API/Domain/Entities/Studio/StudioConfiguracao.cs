namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Preferências do Studio por usuário e dados do agente local (um agente por usuário).</summary>
public class StudioConfiguracao : BaseEntity
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Instruções fixas do canal usadas em toda geração de roteiro.</summary>
    public string? InstrucoesCanal { get; set; }

    /// <summary>Intervalo entre palavras (s) a partir do qual vira corte de silêncio.</summary>
    public decimal LimiarSilencio { get; set; } = 0.6m;

    /// <summary>Margem (s) mantida antes e depois da fala em cada corte.</summary>
    public decimal Respiro { get; set; } = 0.15m;

    /// <summary>SHA-256 (hex) do token do agente. O token em si só é mostrado uma vez.</summary>
    public string? AgenteTokenHash { get; set; }
    public DateTime? AgenteTokenGeradoEm { get; set; }
    public string? AgenteNomeMaquina { get; set; }
    public string? AgenteVersao { get; set; }
    public DateTime? AgenteUltimoSinal { get; set; }
}
