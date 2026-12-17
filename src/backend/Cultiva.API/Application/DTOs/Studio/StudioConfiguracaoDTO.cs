namespace Cultiva.API.Application.DTOs.Studio;

public class StudioConfiguracaoDTO
{
    public string? InstrucoesCanal { get; set; }
    public decimal LimiarSilencio { get; set; } = 0.6m;
    public decimal Respiro { get; set; } = 0.15m;

    // Só leitura
    public string InstrucoesPadrao { get; set; } = string.Empty;
    public bool AgenteTemToken { get; set; }
    public DateTime? AgenteTokenGeradoEm { get; set; }
    public StudioAgenteStatusDTO Agente { get; set; } = new();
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
