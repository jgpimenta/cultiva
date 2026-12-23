namespace Cultiva.API.Application.DTOs.Studio;

public class StudioConfiguracaoDTO
{
    public string? InstrucoesCanal { get; set; }
    public string? RodapeDescricao { get; set; }

    // Só leitura
    public string InstrucoesPadrao { get; set; } = string.Empty;
    public bool AgenteTemToken { get; set; }
    public DateTime? AgenteTokenGeradoEm { get; set; }
    public StudioAgenteStatusDTO Agente { get; set; } = new();
}

public class StudioPromptMetadadosDTO
{
    /// <summary>Vazio = sem prompt próprio.</summary>
    public string? Prompt { get; set; }
}

public class StudioAgenteStatusDTO
{
    public bool Conectado { get; set; }
    public DateTime? UltimoSinal { get; set; }
    public string? NomeMaquina { get; set; }
    public string? Versao { get; set; }
}

public class StudioTokenDTO
{
    /// <summary>Mostrado uma única vez. Cole no agente.</summary>
    public string Token { get; set; } = string.Empty;
}
