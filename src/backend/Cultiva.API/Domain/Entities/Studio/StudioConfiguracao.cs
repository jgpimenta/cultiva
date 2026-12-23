namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Preferências do Studio por usuário e dados do agente local (um agente por usuário).</summary>
public class StudioConfiguracao : BaseEntity
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Instruções fixas do canal, usadas em toda chamada de IA do Studio.</summary>
    public string? InstrucoesCanal { get; set; }

    /// <summary>Texto fixo no fim de toda descrição do YouTube (redes, links, contato).</summary>
    public string? RodapeDescricao { get; set; }

    /// <summary>Prompt padrão do usuário para gerar título, descrição e capítulos.</summary>
    public string? PromptMetadados { get; set; }

    /// <summary>SHA-256 (hex) do token do agente. O token em si só é mostrado uma vez.</summary>
    public string? AgenteTokenHash { get; set; }
    public DateTime? AgenteTokenGeradoEm { get; set; }
    public string? AgenteNomeMaquina { get; set; }
    public string? AgenteVersao { get; set; }
    public DateTime? AgenteUltimoSinal { get; set; }
}
