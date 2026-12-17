using System.Text.Json;
using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioTarefaDTO
{
    public Guid Id { get; set; }
    public StudioTarefaTipo Tipo { get; set; }
    public Guid ReferenciaId { get; set; }
    public StudioTarefaStatus Status { get; set; }
    public byte Progresso { get; set; }
    public string? Mensagem { get; set; }
    public string? ResultadoJson { get; set; }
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

    /// <summary>Importar: muda o status da gravação (Importando, Transcrevendo).</summary>
    public StudioGravacaoStatus? StatusGravacao { get; set; }
}

public class AgenteConcluirDTO
{
    public bool Sucesso { get; set; }
    public string? Mensagem { get; set; }
    public JsonElement? Resultado { get; set; }
}

public class AgenteClipeDTO
{
    public string NomeArquivo { get; set; } = string.Empty;
    public string CaminhoRelativo { get; set; } = string.Empty;
    public decimal DuracaoSeg { get; set; }
    public int Largura { get; set; }
    public int Altura { get; set; }
    public decimal Fps { get; set; }
    public DateTime? DtGravacao { get; set; }
}

public class AgenteClipeRegistradoDTO
{
    public Guid Id { get; set; }
    public string CaminhoRelativo { get; set; } = string.Empty;
    public bool Transcrito { get; set; }
}

public class AgenteTranscricaoDTO
{
    public List<StudioPalavraDTO> Palavras { get; set; } = new();
}
