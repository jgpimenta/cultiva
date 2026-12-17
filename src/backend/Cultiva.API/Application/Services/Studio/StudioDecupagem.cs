using System.Globalization;
using System.Text;
using System.Text.Json;
using Cultiva.API.Application.DTOs.Studio;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>
/// Regras de decupagem sem banco e sem IA: frases, repetições, silêncios, trechos mantidos e SRT.
/// As mesmas regras de silêncio existem no Angular (pré-visualização); mantenha as duas iguais.
/// </summary>
public static class StudioDecupagem
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Intervalo (s) que encerra uma frase mesmo sem pontuação.</summary>
    public const double PausaFimDeFrase = 0.8;

    private static readonly HashSet<string> Enchimento = new(StringComparer.Ordinal)
    {
        "e", "é", "então", "entao", "tipo", "né", "ne", "ah", "eh", "hum", "hmm", "uh", "assim", "ó", "o", "a", "aí", "ai"
    };

    // ── Palavras ────────────────────────────────────────────────────────────

    public static List<StudioPalavraDTO> LerPalavras(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? new()
            : JsonSerializer.Deserialize<List<StudioPalavraDTO>>(json, Json) ?? new();

    public static string GravarPalavras(IEnumerable<StudioPalavraDTO> palavras) =>
        JsonSerializer.Serialize(palavras.Select(p => new StudioPalavraDTO
        {
            T = p.T.Trim(),
            I = Math.Round(p.I, 3),
            F = Math.Round(p.F, 3),
            P = Math.Round(p.P, 3)
        }), Json);

    public static List<decimal[]> LerCortes(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? new()
            : JsonSerializer.Deserialize<List<decimal[]>>(json, Json) ?? new();

    public static string? GravarCortes(IEnumerable<decimal[]> cortes)
    {
        var lista = Mesclar(cortes.Select(c => (c[0], c[1]))).Select(c => new[] { Math.Round(c.Ini, 3), Math.Round(c.Fim, 3) }).ToList();
        return lista.Count == 0 ? null : JsonSerializer.Serialize(lista, Json);
    }

    /// <summary>% do tempo do clipe com voz (palavras com confiança ≥ 0,5).</summary>
    public static decimal ProporcaoFala(IReadOnlyList<StudioPalavraDTO> palavras, decimal duracao)
    {
        if (duracao <= 0) return 0;
        var fala = palavras.Where(p => p.P >= 0.5).Sum(p => Math.Max(0, p.F - p.I));
        return Math.Min(100, Math.Round((decimal)fala / duracao * 100, 2));
    }

    // ── Frases ──────────────────────────────────────────────────────────────

    public record Frase(int Ordem, double Inicio, double Fim, string Texto);

    /// <summary>Quebra nas pontuações finais ou em pausas longas.</summary>
    public static List<Frase> MontarFrases(IReadOnlyList<StudioPalavraDTO> palavras)
    {
        var frases = new List<Frase>();
        var atual = new List<StudioPalavraDTO>();

        void Fechar()
        {
            if (atual.Count == 0) return;
            var texto = string.Join(' ', atual.Select(p => p.T.Trim())).Trim();
            if (texto.Length > 0)
                frases.Add(new Frase(frases.Count, atual[0].I, atual[^1].F, texto));
            atual.Clear();
        }

        for (var k = 0; k < palavras.Count; k++)
        {
            var p = palavras[k];
            if (atual.Count > 0 && p.I - atual[^1].F > PausaFimDeFrase)
                Fechar();
            atual.Add(p);
            var t = p.T.TrimEnd();
            if (t.EndsWith('.') || t.EndsWith('?') || t.EndsWith('!'))
                Fechar();
        }
        Fechar();
        return frases;
    }

    // ── Repetições ──────────────────────────────────────────────────────────

    /// <summary>Uma frase na ordem da gravação (Posicao = ordem do clipe).</summary>
    public record FraseGravacao(Guid TrechoId, int Posicao, string Texto);

    /// <summary>
    /// Agrupa tentativas da mesma fala. Devolve TrechoId → (grupo, melhor). Só aparecem trechos com repetição.
    /// A última tentativa de cada grupo é a escolhida.
    /// </summary>
    public static Dictionary<Guid, (int Grupo, bool Melhor)> DetectarRepeticoes(IReadOnlyList<FraseGravacao> frases)
    {
        var tokens = frases.Select(f => Tokens(f.Texto)).ToList();
        var pai = Enumerable.Range(0, frases.Count).ToArray();
        int Raiz(int x) { while (pai[x] != x) x = pai[x] = pai[pai[x]]; return x; }

        for (var a = 0; a < frases.Count; a++)
        {
            for (var b = a + 1; b < frases.Count && b <= a + 8; b++)
            {
                if (frases[b].Posicao - frases[a].Posicao > 2) break; // janela: mesmo clipe ou até 2 clipes depois
                if (Parecidas(tokens[a], tokens[b]))
                    pai[Raiz(b)] = Raiz(a);
            }
        }

        var resultado = new Dictionary<Guid, (int, bool)>();
        var grupoNumero = 0;
        foreach (var grupo in Enumerable.Range(0, frases.Count).GroupBy(Raiz).Where(g => g.Count() > 1).OrderBy(g => g.Min()))
        {
            grupoNumero++;
            var ultimo = grupo.Max();
            foreach (var i in grupo)
                resultado[frases[i].TrechoId] = (grupoNumero, i == ultimo);
        }
        return resultado;
    }

    private static bool Parecidas(List<string> a, List<string> b)
    {
        if (a.Count < 2 || b.Count < 2) return false;

        // Começo interrompido: "a igreja foi" ... "a igreja foi construída em 1890"
        if (a.Count < b.Count && b.Take(a.Count).SequenceEqual(a)) return true;

        if (a.Count >= 4 && b.Count >= 4 && a.Take(4).SequenceEqual(b.Take(4))) return true;

        if (Math.Min(a.Count, b.Count) < 3) return false;
        var sa = a.ToHashSet();
        var sb = b.ToHashSet();
        var inter = sa.Count(sb.Contains);
        var uniao = sa.Count + sb.Count - inter;
        return uniao > 0 && (double)inter / uniao >= 0.6;
    }

    private static List<string> Tokens(string texto)
    {
        var semAcento = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            semAcento.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }
        return semAcento.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => !Enchimento.Contains(t))
            .ToList();
    }

    // ── Silêncios e trechos mantidos ────────────────────────────────────────

    /// <summary>Cortes de silêncio dentro da janela [ini, fim]. Sem palavras (B-roll) não há corte.</summary>
    public static List<(decimal Ini, decimal Fim)> CortesDeSilencio(
        IReadOnlyList<StudioPalavraDTO> palavras, decimal ini, decimal fim, decimal limiar, decimal respiro)
    {
        var dentro = palavras.Where(p => (decimal)p.F > ini && (decimal)p.I < fim).OrderBy(p => p.I).ToList();
        var cortes = new List<(decimal, decimal)>();
        if (dentro.Count == 0) return cortes;

        var primeira = (decimal)dentro[0].I;
        if (primeira - ini > limiar)
            cortes.Add((ini, primeira - respiro));

        for (var k = 0; k < dentro.Count - 1; k++)
        {
            var a = (decimal)dentro[k].F;
            var b = (decimal)dentro[k + 1].I;
            if (b - a > limiar)
                cortes.Add((a + respiro, b - respiro));
        }

        var ultima = (decimal)dentro[^1].F;
        if (fim - ultima > limiar)
            cortes.Add((ultima + respiro, fim));

        return Mesclar(cortes.Where(c => c.Item2 - c.Item1 > 0.05m));
    }

    public static List<(decimal Ini, decimal Fim)> Mesclar(IEnumerable<(decimal Ini, decimal Fim)> cortes)
    {
        var resultado = new List<(decimal Ini, decimal Fim)>();
        foreach (var c in cortes.Where(c => c.Fim > c.Ini).OrderBy(c => c.Ini))
        {
            if (resultado.Count > 0 && c.Ini <= resultado[^1].Fim)
                resultado[^1] = (resultado[^1].Ini, Math.Max(resultado[^1].Fim, c.Fim));
            else
                resultado.Add(c);
        }
        return resultado;
    }

    /// <summary>Janela menos os cortes. Pedaços menores que 50 ms são descartados.</summary>
    public static List<(decimal Ini, decimal Fim)> TrechosMantidos(decimal ini, decimal fim, IEnumerable<decimal[]> cortes)
    {
        var mantidos = new List<(decimal, decimal)>();
        var cursor = ini;
        foreach (var c in Mesclar(cortes.Select(x => (Math.Max(ini, x[0]), Math.Min(fim, x[1])))))
        {
            if (c.Ini > cursor) mantidos.Add((cursor, c.Ini));
            cursor = Math.Max(cursor, c.Fim);
        }
        if (fim > cursor) mantidos.Add((cursor, fim));
        return mantidos.Where(m => m.Item2 - m.Item1 >= 0.05m).ToList();
    }

    // ── Legenda ─────────────────────────────────────────────────────────────

    /// <summary>Um pedaço do vídeo final: trecho mantido de um clipe e as palavras do clipe.</summary>
    public record PedacoLegenda(decimal Ini, decimal Fim, IReadOnlyList<StudioPalavraDTO> Palavras);

    /// <summary>SRT com os tempos recalculados para a sequência montada.</summary>
    public static string GerarSrt(IEnumerable<PedacoLegenda> pedacos)
    {
        var palavrasFinais = new List<(double I, double F, string T)>();
        double deslocamento = 0;
        foreach (var p in pedacos)
        {
            foreach (var w in p.Palavras)
            {
                var meio = (decimal)((w.I + w.F) / 2);
                if (meio < p.Ini || meio > p.Fim) continue;
                var i = deslocamento + Math.Max(0, w.I - (double)p.Ini);
                var f = deslocamento + Math.Min((double)(p.Fim - p.Ini), w.F - (double)p.Ini);
                palavrasFinais.Add((i, Math.Max(i + 0.05, f), w.T.Trim()));
            }
            deslocamento += (double)(p.Fim - p.Ini);
        }

        var sb = new StringBuilder();
        var n = 0;
        var linha = new List<(double I, double F, string T)>();

        void Emitir()
        {
            if (linha.Count == 0) return;
            n++;
            sb.Append(n).Append('\n')
              .Append(Tempo(linha[0].I)).Append(" --> ").Append(Tempo(linha[^1].F)).Append('\n')
              .Append(string.Join(' ', linha.Select(l => l.T))).Append("\n\n");
            linha.Clear();
        }

        foreach (var w in palavrasFinais)
        {
            if (linha.Count > 0)
            {
                var tamanho = linha.Sum(l => l.T.Length + 1) + w.T.Length;
                if (tamanho > 42 || w.F - linha[0].I > 3.5 || w.I - linha[^1].F > 0.6) Emitir();
            }
            linha.Add(w);
            if (w.T.EndsWith('.') || w.T.EndsWith('?') || w.T.EndsWith('!')) Emitir();
        }
        Emitir();
        return sb.ToString();
    }

    private static string Tempo(double s)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, s));
        return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00},{t.Milliseconds:000}";
    }

    public static string FormatarDuracao(decimal segundos)
    {
        var t = TimeSpan.FromSeconds((double)segundos);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }

    /// <summary>"Igreja São Benedito!" vira "igreja-sao-benedito" (nomes de arquivo e pasta).</summary>
    public static string Slug(string texto, int maximo = 40)
    {
        var sb = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        var slug = sb.ToString().Trim('-');
        if (slug.Length > maximo) slug = slug[..maximo].TrimEnd('-');
        return slug.Length == 0 ? "video" : slug;
    }
}
