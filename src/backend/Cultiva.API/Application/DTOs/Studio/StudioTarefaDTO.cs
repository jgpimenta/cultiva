using System.Text.Json;
using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioTarefaDTO
{
    public Guid Id { get; set; }
    public StudioTarefaStatus Status { get; set; }
    public byte Progresso { get; set; }
    public string? Mensagem { get; set; }
    public DateTime DtCriacao { get; set; }
    public DateTime? DtInicio { get; set; }
    public DateTime? DtFim { get; set; }
}

// ── Contrato com o agente local ─────────────────────────────────────────────

public class AgenteSinalDTO
{
    public string? NomeMaquina { get; set; }
    public string? Versao { get; set; }
}

public class AgenteTarefaDTO
{
    public Guid Id { get; set; }
    public StudioTarefaTipo Tipo { get; set; }
    public Guid ReferenciaId { get; set; }
    public JsonElement? Parametros { get; set; }
}

public class AgenteProgressoDTO
{
    public byte Progresso { get; set; }
    public string? Mensagem { get; set; }
}

public class AgenteConcluirDTO
{
    public bool Sucesso { get; set; }
    public string? Mensagem { get; set; }
    public JsonElement? Resultado { get; set; }
}

public class AgentePalavraDTO
{
    public string T { get; set; } = string.Empty;
    public double I { get; set; }
    public double F { get; set; }
}

public class AgenteTranscricaoDTO
{
    public string Arquivo { get; set; } = string.Empty;
    public decimal DuracaoSeg { get; set; }
    public List<AgentePalavraDTO> Palavras { get; set; } = new();
}
