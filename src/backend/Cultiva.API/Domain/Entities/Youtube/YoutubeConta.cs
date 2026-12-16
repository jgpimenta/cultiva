namespace Cultiva.API.Domain.Entities.Youtube;

/// <summary>
/// Conta (canal) do YouTube ligada a um projeto. Uma por projeto.
/// A conta Google pode ser diferente da usada para entrar no Cultiva:
/// o acesso é dado pelo OAuth do Google e guardamos só o refresh token (criptografado).
/// </summary>
public class YoutubeConta : BaseEntity
{
    public Guid ProjetoId { get; set; }
    public string CanalId { get; set; } = string.Empty;
    public string CanalTitulo { get; set; } = string.Empty;
    public string? CanalHandle { get; set; }
    public string? CanalThumbnail { get; set; }

    /// <summary>Refresh token do Google, criptografado (nunca sai da API).</summary>
    public string RefreshTokenProtegido { get; set; } = string.Empty;

    /// <summary>Inscritos do canal: só o valor atual, sem histórico.</summary>
    public long? Inscritos { get; set; }
    public DateTime? DtInscritos { get; set; }

    public Guid UsuarioConectouId { get; set; }

    /// <summary>Agendamento do relatório de alcance (impressões e CTR) na Reporting API.</summary>
    public string? ReportingJobId { get; set; }

    /// <summary>Data de criação do último arquivo de relatório já importado.</summary>
    public DateTime? DtUltimoRelatorio { get; set; }

    public Projeto Projeto { get; set; } = null!;
}
