using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Cultiva.API.Infrastructure.ExternalServices.Youtube;

public record YoutubeCanalPublicoDados(
    string Id,
    string Titulo,
    string? Handle,
    string? Thumbnail,
    DateTime? DtCriacao,
    long? Inscritos,
    int VideosPublicados,
    string? PlaylistUploads);

public record YoutubeVideoPublicoDados(string Id, string Titulo, string? Thumbnail, DateTime? DtPublicacao, long Visualizacoes, bool Short = false);

/// <summary>
/// Leitura de dados públicos de qualquer canal na YouTube Data API v3, autenticada só com API key
/// (sem OAuth). Custo de cota: 1 unidade por chamada, exceto a busca por nome (100 unidades).
/// </summary>
public partial class YoutubeDadosPublicosClient
{
    private const string UrlData = "https://www.googleapis.com/youtube/v3/";

    private readonly HttpClient _http;
    private readonly YoutubeOptions _opcoes;

    public YoutubeDadosPublicosClient(HttpClient http, IOptions<YoutubeOptions> opcoes)
    {
        _http = http;
        _opcoes = opcoes.Value;
    }

    public bool Configurado => !string.IsNullOrWhiteSpace(_opcoes.ApiKey);

    /// <summary>
    /// Encontra o canal a partir do que o usuário digitou: link do canal, @handle, ID (UC...) ou nome.
    /// Devolve null se não encontrar.
    /// </summary>
    public async Task<YoutubeCanalPublicoDados?> LocalizarCanalAsync(string entrada, CancellationToken ct)
    {
        var texto = entrada.Trim();

        // Link: youtube.com/@handle, youtube.com/channel/UC..., youtube.com/c/nome, youtube.com/user/nome
        var link = RegexLink().Match(texto);
        if (link.Success)
        {
            var tipo = link.Groups["tipo"].Value;
            var valor = Uri.UnescapeDataString(link.Groups["valor"].Value);
            if (tipo.StartsWith('@')) return await ObterCanalAsync("forHandle=" + Esc("@" + valor), ct);
            if (tipo == "channel/") return await ObterCanalAsync("id=" + Esc(valor), ct);
            if (tipo == "user/")
            {
                return await ObterCanalAsync("forUsername=" + Esc(valor), ct)
                    ?? await BuscarPorNomeAsync(valor, ct);
            }
            texto = valor; // /c/nome: nome personalizado antigo, sem consulta direta
        }

        if (RegexIdCanal().IsMatch(texto))
        {
            return await ObterCanalAsync("id=" + Esc(texto), ct);
        }

        if (texto.StartsWith('@'))
        {
            return await ObterCanalAsync("forHandle=" + Esc(texto), ct);
        }

        // Sem espaço: tenta primeiro como @handle (barato), depois busca por nome
        if (!texto.Contains(' '))
        {
            var porHandle = await ObterCanalAsync("forHandle=" + Esc("@" + texto), ct);
            if (porHandle is not null) return porHandle;
        }

        return await BuscarPorNomeAsync(texto, ct);
    }

    /// <summary>Dados atuais do canal pelo ID (UC...).</summary>
    public Task<YoutubeCanalPublicoDados?> ObterCanalPorIdAsync(string canalId, CancellationToken ct)
        => ObterCanalAsync("id=" + Esc(canalId), ct);

    /// <summary>Todos os vídeos públicos da playlist de envios, com as visualizações atuais.</summary>
    public async Task<List<YoutubeVideoPublicoDados>> ListarVideosAsync(string playlistUploads, CancellationToken ct)
    {
        var ids = new List<string>();
        string? pagina = null;
        do
        {
            var url = $"playlistItems?part=contentDetails&maxResults=50&playlistId={Esc(playlistUploads)}"
                + (pagina is null ? string.Empty : "&pageToken=" + Esc(pagina));
            JsonElement json;
            try
            {
                json = await GetAsync(url, ct);
            }
            catch (YoutubeApiException ex) when (ex.Status == System.Net.HttpStatusCode.NotFound)
            {
                // Canal sem nenhum vídeo: a playlist de envios não existe
                return new List<YoutubeVideoPublicoDados>();
            }

            if (json.TryGetProperty("items", out var itens))
            {
                foreach (var item in itens.EnumerateArray())
                {
                    if (item.TryGetProperty("contentDetails", out var cd) && cd.TryGetProperty("videoId", out var vid))
                    {
                        ids.Add(vid.GetString()!);
                    }
                }
            }

            pagina = json.TryGetProperty("nextPageToken", out var np) ? np.GetString() : null;
        }
        while (pagina is not null);

        var videos = new List<YoutubeVideoPublicoDados>(ids.Count);
        foreach (var lote in ids.Distinct().Chunk(50))
        {
            var json = await GetAsync($"videos?part=snippet,statistics&maxResults=50&id={Esc(string.Join(",", lote))}", ct);
            if (!json.TryGetProperty("items", out var itens)) continue;

            foreach (var item in itens.EnumerateArray())
            {
                var snippet = item.GetProperty("snippet");
                long views = 0;
                if (item.TryGetProperty("statistics", out var est) && est.TryGetProperty("viewCount", out var vc))
                {
                    long.TryParse(vc.GetString(), out views);
                }

                videos.Add(new YoutubeVideoPublicoDados(
                    item.GetProperty("id").GetString()!,
                    snippet.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                    Thumbnail(snippet),
                    Data(snippet, "publishedAt"),
                    views));
            }
        }

        return videos;
    }

    /// <summary>
    /// IDs dos Shorts do canal, pela playlist automática "UUSH" + ID do canal sem o "UC".
    /// O YouTube não documenta essa playlist, mas a Data API a atende; sem Shorts ela não existe (404).
    /// </summary>
    public async Task<HashSet<string>> ListarIdsShortsAsync(string canalId, CancellationToken ct)
    {
        var ids = new HashSet<string>();
        if (!canalId.StartsWith("UC")) return ids;

        var playlist = "UUSH" + canalId[2..];
        string? pagina = null;
        do
        {
            var url = $"playlistItems?part=contentDetails&maxResults=50&playlistId={Esc(playlist)}"
                + (pagina is null ? string.Empty : "&pageToken=" + Esc(pagina));
            JsonElement json;
            try
            {
                json = await GetAsync(url, ct);
            }
            catch (YoutubeApiException ex) when (ex.Status == System.Net.HttpStatusCode.NotFound)
            {
                return ids;
            }

            if (json.TryGetProperty("items", out var itens))
            {
                foreach (var item in itens.EnumerateArray())
                {
                    if (item.TryGetProperty("contentDetails", out var cd) && cd.TryGetProperty("videoId", out var vid))
                    {
                        ids.Add(vid.GetString()!);
                    }
                }
            }

            pagina = json.TryGetProperty("nextPageToken", out var np) ? np.GetString() : null;
        }
        while (pagina is not null);

        return ids;
    }

    /// <summary>Todos os vídeos do canal, já marcados como Short ou longo.</summary>
    public async Task<List<YoutubeVideoPublicoDados>> ListarVideosClassificadosAsync(
        string canalId, string playlistUploads, CancellationToken ct)
    {
        var videos = await ListarVideosAsync(playlistUploads, ct);
        var shorts = await ListarIdsShortsAsync(canalId, ct);
        return videos.Select(v => v with { Short = shorts.Contains(v.Id) }).ToList();
    }

    // ─── Apoio ────────────────────────────────────────────────────────────────

    private async Task<YoutubeCanalPublicoDados?> BuscarPorNomeAsync(string nome, CancellationToken ct)
    {
        var json = await GetAsync($"search?part=snippet&type=channel&maxResults=1&q={Esc(nome)}", ct);
        if (!json.TryGetProperty("items", out var itens) || itens.GetArrayLength() == 0) return null;

        var id = itens[0].GetProperty("snippet").GetProperty("channelId").GetString();
        return id is null ? null : await ObterCanalAsync("id=" + Esc(id), ct);
    }

    private async Task<YoutubeCanalPublicoDados?> ObterCanalAsync(string filtro, CancellationToken ct)
    {
        var json = await GetAsync("channels?part=snippet,statistics,contentDetails&" + filtro, ct);
        if (!json.TryGetProperty("items", out var itens) || itens.GetArrayLength() == 0) return null;

        var canal = itens[0];
        var snippet = canal.GetProperty("snippet");

        long? inscritos = null;
        var videos = 0;
        if (canal.TryGetProperty("statistics", out var est))
        {
            var oculto = est.TryGetProperty("hiddenSubscriberCount", out var h) && h.ValueKind == JsonValueKind.True;
            if (!oculto && est.TryGetProperty("subscriberCount", out var sc) && long.TryParse(sc.GetString(), out var n))
            {
                inscritos = n;
            }
            if (est.TryGetProperty("videoCount", out var vc)) int.TryParse(vc.GetString(), out videos);
        }

        string? uploads = null;
        if (canal.TryGetProperty("contentDetails", out var cd)
            && cd.TryGetProperty("relatedPlaylists", out var rp)
            && rp.TryGetProperty("uploads", out var up))
        {
            uploads = up.GetString();
        }

        return new YoutubeCanalPublicoDados(
            canal.GetProperty("id").GetString()!,
            snippet.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
            snippet.TryGetProperty("customUrl", out var cu) ? cu.GetString() : null,
            Thumbnail(snippet),
            Data(snippet, "publishedAt"),
            inscritos,
            videos,
            uploads);
    }

    private async Task<JsonElement> GetAsync(string caminho, CancellationToken ct)
    {
        var url = UrlData + caminho + "&key=" + Esc(_opcoes.ApiKey!);
        using var resposta = await _http.GetAsync(url, ct);
        var texto = await resposta.Content.ReadAsStringAsync(ct);

        if (!resposta.IsSuccessStatusCode)
        {
            throw new YoutubeApiException(resposta.StatusCode, ExtrairMensagem(texto));
        }

        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    private static string Esc(string valor) => Uri.EscapeDataString(valor);

    private static DateTime? Data(JsonElement snippet, string campo)
        => snippet.TryGetProperty(campo, out var p)
           && DateTime.TryParse(p.GetString(), CultureInfo.InvariantCulture,
               DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
            ? d
            : null;

    private static string? Thumbnail(JsonElement snippet)
    {
        if (!snippet.TryGetProperty("thumbnails", out var thumbs)) return null;

        foreach (var tamanho in new[] { "medium", "default", "high" })
        {
            if (thumbs.TryGetProperty(tamanho, out var t) && t.TryGetProperty("url", out var u))
            {
                return u.GetString();
            }
        }

        return null;
    }

    private static string ExtrairMensagem(string texto)
    {
        try
        {
            var json = JsonDocument.Parse(texto).RootElement;
            if (json.TryGetProperty("error", out var erro) && erro.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? texto;
            }
        }
        catch (JsonException)
        {
            // resposta não é JSON
        }

        return texto.Length > 300 ? texto[..300] : texto;
    }

    [GeneratedRegex(@"youtube\.com/(?<tipo>@|channel/|c/|user/)(?<valor>[^/?#\s]+)", RegexOptions.IgnoreCase)]
    private static partial Regex RegexLink();

    [GeneratedRegex(@"^UC[\w-]{22}$")]
    private static partial Regex RegexIdCanal();
}
