namespace Cultiva.API.Application.DTOs.Studio;

public class StudioRoteiroGerarDTO
{
    /// <summary>Pedido do momento (ex.: "falar da lenda do sino, tom leve").</summary>
    public string? Instrucoes { get; set; }

    /// <summary>Blocos a gerar: hook, desenvolvimento, cta, finalizacao, cenas. Vazio = todos.</summary>
    public List<string>? Blocos { get; set; }

    /// <summary>Texto atual dos blocos (pode ainda não estar salvo): a IA respeita e completa.</summary>
    public string? RoteiroHook { get; set; }
    public string? RoteiroDesenvolvimento { get; set; }
    public string? RoteiroCta { get; set; }
    public string? RoteiroFinalizacao { get; set; }
}

public class StudioCtaSugestaoDTO
{
    public string Texto { get; set; } = string.Empty;
    public string Momento { get; set; } = string.Empty;
}

public class StudioCenaDTO
{
    public string Bloco { get; set; } = string.Empty;
    public string Cena { get; set; } = string.Empty;
}

/// <summary>Proposta da IA. Nada é gravado: o usuário escolhe o que usar.</summary>
public class StudioRoteiroPropostaDTO
{
    public List<string> Hooks { get; set; } = new();
    public string? Desenvolvimento { get; set; }
    public List<StudioCtaSugestaoDTO> Ctas { get; set; } = new();
    public List<string> Finalizacoes { get; set; } = new();
    public List<StudioCenaDTO> Cenas { get; set; } = new();
}

public class StudioRoteiroRevisaoDTO
{
    public List<string> Comentarios { get; set; } = new();
    public string? Hook { get; set; }
    public string? Desenvolvimento { get; set; }
    public string? Cta { get; set; }
    public string? Finalizacao { get; set; }
}
