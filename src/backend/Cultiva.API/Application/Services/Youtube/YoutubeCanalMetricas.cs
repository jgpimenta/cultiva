using System.Globalization;
using Cultiva.API.Infrastructure.ExternalServices.Youtube;

namespace Cultiva.API.Application.Services.Youtube;

public record YoutubeVideoIntervalo(string VideoId, string Titulo, DateTime DtPublicacao, long Visualizacoes, int? DiasDesdeAnterior);

public record YoutubeVisualizacoesMes(string Mes, bool Parcial, int Videos, long Visualizacoes, long? MediaVisualizacoes);

public record YoutubeIntervaloForaPadrao(DateTime DtAnterior, string TituloAnterior, DateTime DtSeguinte, string TituloSeguinte, int Dias);

public record YoutubeMetricasPublicacao(
    DateTime? DtPrimeiroVideo,
    DateTime? DtUltimoVideo,
    double? MediaVideosMes,
    double? MedianaIntervaloDias,
    double? MediaIntervaloUltimos10Dias,
    List<YoutubeVideoIntervalo> UltimosVideos,
    List<YoutubeVisualizacoesMes>? VisualizacoesMensais,
    List<YoutubeIntervaloForaPadrao> IntervalosForaPadrao);

/// <summary>
/// Métricas de frequência de postagem e de visualizações a partir da lista de vídeos do canal.
/// Considera só vídeos publicados até a data de referência (dá para calcular "como era" numa data passada,
/// mas as visualizações são sempre as atuais: por isso podem ser omitidas).
/// </summary>
public static class YoutubeCanalMetricas
{
    private const int UltimosN = 10;
    private const int MesesVisualizacoes = 3;

    /// <summary>
    /// Um intervalo é "fora do padrão" quando passa de 3x a mediana dos intervalos do canal
    /// e tem pelo menos 14 dias a mais que ela (evita alarmes em quem posta todo dia).
    /// </summary>
    private const double FatorForaPadrao = 3;
    private const int FolgaMinimaDias = 14;

    public static YoutubeMetricasPublicacao Calcular(
        IEnumerable<YoutubeVideoPublicoDados> videos, DateTime referenciaUtc, bool incluirVisualizacoes = true)
    {
        var lista = videos
            .Where(v => v.DtPublicacao.HasValue && v.DtPublicacao.Value <= referenciaUtc)
            .OrderBy(v => v.DtPublicacao)
            .ToList();

        if (lista.Count == 0)
        {
            return new YoutubeMetricasPublicacao(null, null, null, null, null, new(),
                incluirVisualizacoes ? VisualizacoesMensais(lista, referenciaUtc) : null, new());
        }

        var datas = lista.Select(v => v.DtPublicacao!.Value).ToList();
        var intervalos = new List<int>();
        for (var i = 1; i < datas.Count; i++)
        {
            intervalos.Add(Dias(datas[i - 1], datas[i]));
        }

        var primeiro = datas[0];
        var meses = Math.Max(1.0, (referenciaUtc - primeiro).TotalDays / (365.25 / 12));
        double? mediana = intervalos.Count > 0 ? Mediana(intervalos) : null;

        // Últimos 10 vídeos, do mais novo para o mais antigo, com os dias desde o vídeo anterior
        var inicio = Math.Max(0, lista.Count - UltimosN);
        var ultimos = new List<YoutubeVideoIntervalo>();
        for (var i = lista.Count - 1; i >= inicio; i--)
        {
            var v = lista[i];
            ultimos.Add(new YoutubeVideoIntervalo(v.Id, v.Titulo, datas[i], v.Visualizacoes,
                i > 0 ? intervalos[i - 1] : null));
        }
        var intervalosUltimos = ultimos.Where(u => u.DiasDesdeAnterior.HasValue).Select(u => u.DiasDesdeAnterior!.Value).ToList();

        var foraPadrao = new List<YoutubeIntervaloForaPadrao>();
        if (mediana.HasValue && intervalos.Count >= 3)
        {
            var limite = Math.Max(mediana.Value * FatorForaPadrao, mediana.Value + FolgaMinimaDias);
            for (var i = 1; i < lista.Count; i++)
            {
                if (intervalos[i - 1] > limite)
                {
                    foraPadrao.Add(new YoutubeIntervaloForaPadrao(
                        datas[i - 1], lista[i - 1].Titulo, datas[i], lista[i].Titulo, intervalos[i - 1]));
                }
            }
        }

        return new YoutubeMetricasPublicacao(
            primeiro,
            datas[^1],
            Math.Round(lista.Count / meses, 2),
            mediana,
            intervalosUltimos.Count > 0 ? Math.Round(intervalosUltimos.Average(), 1) : null,
            ultimos,
            incluirVisualizacoes ? VisualizacoesMensais(lista, referenciaUtc) : null,
            foraPadrao);
    }

    /// <summary>
    /// Últimos 3 meses do calendário (o mês da coleta conta como parcial): vídeos publicados no mês,
    /// soma e média das visualizações atuais desses vídeos.
    /// </summary>
    private static List<YoutubeVisualizacoesMes> VisualizacoesMensais(List<YoutubeVideoPublicoDados> lista, DateTime referencia)
    {
        var resultado = new List<YoutubeVisualizacoesMes>();
        var mesAtual = new DateTime(referencia.Year, referencia.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var k = 0; k < MesesVisualizacoes; k++)
        {
            var ini = mesAtual.AddMonths(-k);
            var fim = ini.AddMonths(1);
            var doMes = lista.Where(v => v.DtPublicacao >= ini && v.DtPublicacao < fim).ToList();
            var soma = doMes.Sum(v => v.Visualizacoes);
            resultado.Add(new YoutubeVisualizacoesMes(
                ini.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                k == 0,
                doMes.Count,
                soma,
                doMes.Count > 0 ? soma / doMes.Count : null));
        }
        return resultado;
    }

    private static int Dias(DateTime de, DateTime ate) => (int)Math.Round((ate - de).TotalDays);

    private static double Mediana(List<int> valores)
    {
        var o = valores.OrderBy(x => x).ToList();
        var m = o.Count / 2;
        return o.Count % 2 == 1 ? o[m] : (o[m - 1] + o[m]) / 2.0;
    }
}
