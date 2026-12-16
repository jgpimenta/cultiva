namespace Cultiva.API.Domain.Entities.Youtube;

/// <summary>
/// Impressões e cliques das miniaturas de um vídeo num dia, vindos do relatório diário
/// "channel_reach_basic_a1" da YouTube Reporting API. O total do vídeo é a soma dos dias.
/// Se o YouTube gerar de novo o relatório de um dia (dados corrigidos), o dia é substituído.
/// </summary>
public class YoutubeImpressaoDiaria
{
    public long Id { get; set; }
    public Guid ProjetoId { get; set; }

    /// <summary>ID do vídeo no YouTube.</summary>
    public string VideoId { get; set; } = string.Empty;
    public DateOnly Data { get; set; }
    public long Impressoes { get; set; }

    /// <summary>Cliques estimados (impressões × CTR do dia).</summary>
    public double Cliques { get; set; }

    /// <summary>Quando o YouTube gerou o relatório de onde veio a linha.</summary>
    public DateTime DtRelatorio { get; set; }
}
