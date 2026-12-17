using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Fila de trabalho do agente local (importar, transcrever, exportar, limpar).</summary>
public class StudioTarefa : BaseEntity
{
    public Guid UsuarioId { get; set; }

    public StudioTarefaTipo Tipo { get; set; }

    /// <summary>Gravação (importar/transcrever), vídeo (exportar) ou ideia (limpar).</summary>
    public Guid ReferenciaId { get; set; }

    public string? ParametrosJson { get; set; }
    public StudioTarefaStatus Status { get; set; } = StudioTarefaStatus.Pendente;
    public byte Progresso { get; set; }
    public string? Mensagem { get; set; }
    public string? ResultadoJson { get; set; }
    public DateTime? DtInicio { get; set; }
    public DateTime? DtFim { get; set; }
}
