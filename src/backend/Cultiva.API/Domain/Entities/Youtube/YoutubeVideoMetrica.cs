namespace Cultiva.API.Domain.Entities.Youtube;

/// <summary>
/// Foto dos indicadores de um vídeo no momento da coleta (histórico).
/// Valores são acumulados desde a publicação. Percentuais vão de 0 a 100.
/// Campos nulos = a API do YouTube não devolveu o dado.
/// </summary>
public class YoutubeVideoMetrica : BaseEntity
{
    public Guid YoutubeVideoId { get; set; }
    public Guid YoutubeSincronizacaoId { get; set; }
    public DateTime DtColeta { get; set; }

    public long Visualizacoes { get; set; }
    public double MinutosExibicao { get; set; }
    public long InscritosGanhos { get; set; }
    public long? Impressoes { get; set; }
    public double? TaxaCliques { get; set; }
    public double? DuracaoMediaSegundos { get; set; }
    public double? PorcentagemMediaVisualizada { get; set; }

    /// <summary>% do público que chegou ao fim do vídeo.</summary>
    public double? RetencaoTotal { get; set; }

    /// <summary>% do público ainda assistindo aos 30 segundos.</summary>
    public double? Retencao30s { get; set; }

    /// <summary>JSON: as 3 principais origens de tráfego [{nome, percentual}].</summary>
    public string? OrigensTrafego { get; set; }

    /// <summary>JSON: os 3 principais dispositivos [{nome, percentual}].</summary>
    public string? Dispositivos { get; set; }

    /// <summary>Shorts: visualizações engajadas (quem continuou assistindo).</summary>
    public long? VisualizacoesEngajadas { get; set; }

    /// <summary>Shorts: % que continuou assistindo (o resto deslizou / ignorou).</summary>
    public double? PercentualContinuaram { get; set; }

    public YoutubeVideo Video { get; set; } = null!;
    public YoutubeSincronizacao Sincronizacao { get; set; } = null!;
}
