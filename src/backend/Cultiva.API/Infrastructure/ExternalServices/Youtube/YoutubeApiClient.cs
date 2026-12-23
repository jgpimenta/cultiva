using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.Extensions.Options;

namespace Cultiva.API.Infrastructure.ExternalServices.Youtube;

/// <summary>
/// Configuração (seção "YouTube"). O ClientSecret NÃO fica no appsettings:
///   dotnet user-secrets set "YouTube:ClientSecret" "..."
/// ou variável de ambiente YouTube__ClientSecret no servidor.
///
/// No Google Cloud Console: credencial OAuth "Aplicativo da Web", com as APIs
/// "YouTube Data API v3" e "YouTube Analytics API" ativadas e o RedirectUri abaixo
/// cadastrado em "URIs de redirecionamento autorizados".
/// </summary>
public class YoutubeOptions
{
    public const string Secao = "YouTube";

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }

    /// <summary>Endereço da API que recebe a volta do Google (…/Youtube/oauth/retorno).</summary>
    public string? RedirectUri { get; set; }

    /// <summary>Endereço do front para onde o usuário volta depois de autorizar (…/youtube).</summary>
    public string? UrlFrontend { get; set; }

    /// <summary>Chave para criptografar os tokens. Se vazia, usa Jwt:SecretKey.</summary>
    public string? ChaveCriptografia { get; set; }

    /// <summary>Chamadas simultâneas à API de Analytics (por vídeo).</summary>
    public int ParalelismoAnalytics { get; set; } = 6;

    /// <summary>
    /// Chave de API (Google Cloud > Credenciais > Chave de API, restrita à YouTube Data API v3)
    /// para ler dados públicos de qualquer canal. Fica fora do appsettings:
    ///   dotnet user-secrets set "YouTube:ApiKey" "..."  ou variável YouTube__ApiKey.
    /// </summary>
    public string? ApiKey { get; set; }

    public bool Configurado =>
        !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret)
        && !string.IsNullOrWhiteSpace(RedirectUri);
}

/// <summary>O Google recusou o refresh token (acesso revogado ou expirado): é preciso conectar de novo.</summary>
public class YoutubeAcessoRevogadoException(string mensagem) : Exception(mensagem);

/// <summary>Erro devolvido pelas APIs do Google.</summary>
public class YoutubeApiException(HttpStatusCode status, string mensagem) : Exception(mensagem)
{
    public HttpStatusCode Status { get; } = status;
}

public record YoutubeTokens(string AccessToken, string? RefreshToken);

/// <summary>Agendamento de relatório na YouTube Reporting API.</summary>
public record YoutubeReportingJob(string Id, string ReportTypeId);

/// <summary>Arquivo de um relatório diário gerado pela Reporting API.</summary>
public record YoutubeReportingArquivo(string Id, DateTime Inicio, DateTime Fim, DateTime Criacao, string UrlDownload);

public record YoutubeCanal(string Id, string Titulo, string? Handle, string? Thumbnail, long? Inscritos, string? PlaylistUploads);

/// <summary>Privacidade: "public", "unlisted" ou "private".</summary>
public record YoutubeVideoDados(string Id, string Titulo, DateTime DtPostagem, int DuracaoSegundos, string? Thumbnail, string Privacidade)
{
    public bool Publico => Privacidade == "public";
}

/// <summary>Resposta de um relatório do YouTube Analytics: colunas e linhas.</summary>
public class YoutubeRelatorio
{
    public List<string> Colunas { get; } = new();
    public List<JsonElement[]> Linhas { get; } = new();

    public int Indice(string coluna) => Colunas.IndexOf(coluna);
}

/// <summary>Cliente HTTP das APIs do Google usadas no módulo YouTube (OAuth, Data v3 e Analytics v2).</summary>
public class YoutubeApiClient
{
    private const string UrlAutorizacao = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string UrlToken = "https://oauth2.googleapis.com/token";
    private const string UrlRevogar = "https://oauth2.googleapis.com/revoke";
    private const string UrlData = "https://www.googleapis.com/youtube/v3/";
    private const string UrlAnalytics = "https://youtubeanalytics.googleapis.com/v2/reports";
    private const string UrlReporting = "https://youtubereporting.googleapis.com/v1/";

    // Só leitura: dados do canal e relatórios de Analytics
    private const string Escopos = "https://www.googleapis.com/auth/youtube.readonly https://www.googleapis.com/auth/yt-analytics.readonly";

    /// <summary>Nome do HttpClient sem redirecionamento automático, usado em <see cref="EhShortPeloLinkAsync"/>.</summary>
    public const string NomeSondaShorts = "youtube-sonda-shorts";

    private readonly HttpClient _http;
    private readonly HttpClient _sondaShorts;
    private readonly YoutubeOptions _opcoes;

    public YoutubeApiClient(HttpClient http, IHttpClientFactory fabrica, IOptions<YoutubeOptions> opcoes)
    {
        _http = http;
        _sondaShorts = fabrica.CreateClient(NomeSondaShorts);
        _opcoes = opcoes.Value;
    }

    // ─── OAuth ────────────────────────────────────────────────────────────────

    public string MontarUrlAutorizacao(string estado)
    {
        var parametros = new Dictionary<string, string>
        {
            ["client_id"] = _opcoes.ClientId!,
            ["redirect_uri"] = _opcoes.RedirectUri!,
            ["response_type"] = "code",
            ["scope"] = Escopos,
            ["access_type"] = "offline",
            // consent: garante o refresh token; select_account: permite escolher outra conta Google
            ["prompt"] = "consent select_account",
            ["include_granted_scopes"] = "true",
            ["state"] = estado
        };

        return UrlAutorizacao + "?" + string.Join("&", parametros.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    public async Task<YoutubeTokens> TrocarCodigoAsync(string codigo, CancellationToken ct)
    {
        var json = await PostarTokenAsync(new Dictionary<string, string>
        {
            ["code"] = codigo,
            ["client_id"] = _opcoes.ClientId!,
            ["client_secret"] = _opcoes.ClientSecret!,
            ["redirect_uri"] = _opcoes.RedirectUri!,
            ["grant_type"] = "authorization_code"
        }, ct);

        return new YoutubeTokens(
            json.GetProperty("access_token").GetString()!,
            json.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null);
    }

    public async Task<string> ObterAccessTokenAsync(string refreshToken, CancellationToken ct)
    {
        var json = await PostarTokenAsync(new Dictionary<string, string>
        {
            ["refresh_token"] = refreshToken,
            ["client_id"] = _opcoes.ClientId!,
            ["client_secret"] = _opcoes.ClientSecret!,
            ["grant_type"] = "refresh_token"
        }, ct);

        return json.GetProperty("access_token").GetString()!;
    }

    /// <summary>Revoga o acesso no Google (ao desconectar). Falhas são ignoradas.</summary>
    public async Task RevogarAsync(string refreshToken, CancellationToken ct)
    {
        try
        {
            using var conteudo = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = refreshToken });
            using var _ = await _http.PostAsync(UrlRevogar, conteudo, ct);
        }
        catch
        {
            // Desconectar no Cultiva não depende do Google responder
        }
    }

    private async Task<JsonElement> PostarTokenAsync(Dictionary<string, string> campos, CancellationToken ct)
    {
        using var conteudo = new FormUrlEncodedContent(campos);
        using var resposta = await _http.PostAsync(UrlToken, conteudo, ct);
        var texto = await resposta.Content.ReadAsStringAsync(ct);

        if (!resposta.IsSuccessStatusCode)
        {
            if (texto.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase))
            {
                throw new YoutubeAcessoRevogadoException(
                    "O acesso à conta do YouTube expirou ou foi revogado. Conecte a conta novamente.");
            }

            throw new YoutubeApiException(resposta.StatusCode, $"Falha na autenticação com o Google: {ExtrairMensagem(texto)}");
        }

        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    // ─── YouTube Data API v3 ──────────────────────────────────────────────────

    public async Task<YoutubeCanal?> ObterMeuCanalAsync(string accessToken, CancellationToken ct)
    {
        var json = await GetAsync(accessToken, UrlData + "channels?part=snippet,statistics,contentDetails&mine=true", ct);

        if (!json.TryGetProperty("items", out var itens) || itens.GetArrayLength() == 0)
        {
            return null;
        }

        var canal = itens[0];
        var snippet = canal.GetProperty("snippet");
        long? inscritos = null;
        if (canal.TryGetProperty("statistics", out var est)
            && est.TryGetProperty("subscriberCount", out var sc)
            && long.TryParse(sc.GetString(), out var n))
        {
            inscritos = n;
        }

        string? uploads = null;
        if (canal.TryGetProperty("contentDetails", out var cd)
            && cd.TryGetProperty("relatedPlaylists", out var rp)
            && rp.TryGetProperty("uploads", out var up))
        {
            uploads = up.GetString();
        }

        return new YoutubeCanal(
            canal.GetProperty("id").GetString()!,
            snippet.GetProperty("title").GetString() ?? string.Empty,
            snippet.TryGetProperty("customUrl", out var cu) ? cu.GetString() : null,
            Thumbnail(snippet),
            inscritos,
            uploads);
    }

    /// <summary>IDs de todos os vídeos enviados (playlist de uploads), mais novos primeiro.</summary>
    public async Task<List<string>> ListarIdsVideosAsync(string accessToken, string playlistUploads, CancellationToken ct)
    {
        var ids = new List<string>();
        string? pagina = null;

        do
        {
            var url = $"{UrlData}playlistItems?part=contentDetails&maxResults=50&playlistId={Uri.EscapeDataString(playlistUploads)}";
            if (pagina is not null)
            {
                url += "&pageToken=" + Uri.EscapeDataString(pagina);
            }

            var json = await GetAsync(accessToken, url, ct);
            foreach (var item in json.GetProperty("items").EnumerateArray())
            {
                var id = item.GetProperty("contentDetails").GetProperty("videoId").GetString();
                if (!string.IsNullOrEmpty(id))
                {
                    ids.Add(id);
                }
            }

            pagina = json.TryGetProperty("nextPageToken", out var np) ? np.GetString() : null;
        }
        while (pagina is not null);

        return ids.Distinct().ToList();
    }

    public async Task<List<YoutubeVideoDados>> ObterVideosAsync(string accessToken, IReadOnlyList<string> ids, CancellationToken ct)
    {
        var videos = new List<YoutubeVideoDados>();

        foreach (var lote in ids.Chunk(50))
        {
            var json = await GetAsync(accessToken,
                $"{UrlData}videos?part=snippet,contentDetails,status&id={string.Join(',', lote)}", ct);

            foreach (var v in json.GetProperty("items").EnumerateArray())
            {
                var snippet = v.GetProperty("snippet");
                var duracao = 0;
                if (v.TryGetProperty("contentDetails", out var cd) && cd.TryGetProperty("duration", out var d))
                {
                    try { duracao = (int)XmlConvert.ToTimeSpan(d.GetString() ?? "PT0S").TotalSeconds; }
                    catch (FormatException) { duracao = 0; }
                }

                var privacidade = v.TryGetProperty("status", out var st) && st.TryGetProperty("privacyStatus", out var ps)
                    ? ps.GetString() ?? "private"
                    : "private";

                videos.Add(new YoutubeVideoDados(
                    v.GetProperty("id").GetString()!,
                    snippet.GetProperty("title").GetString() ?? string.Empty,
                    snippet.GetProperty("publishedAt").GetDateTime().ToUniversalTime(),
                    duracao,
                    Thumbnail(snippet),
                    privacidade));
            }
        }

        return videos;
    }

    // ─── YouTube Analytics API v2 ─────────────────────────────────────────────

    /// <summary>Consulta um relatório do canal autenticado (ids=channel==MINE).</summary>
    public async Task<YoutubeRelatorio> RelatorioAsync(
        string accessToken, DateOnly inicio, DateOnly fim, string metricas,
        string? dimensoes = null, string? filtros = null, string? ordenacao = null,
        int? maxResultados = null, int? indiceInicial = null, CancellationToken ct = default)
    {
        var url = new StringBuilder(UrlAnalytics)
            .Append("?ids=channel%3D%3DMINE")
            .Append("&startDate=").Append(inicio.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Append("&endDate=").Append(fim.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Append("&metrics=").Append(Uri.EscapeDataString(metricas));

        if (dimensoes is not null) url.Append("&dimensions=").Append(Uri.EscapeDataString(dimensoes));
        if (filtros is not null) url.Append("&filters=").Append(Uri.EscapeDataString(filtros));
        if (ordenacao is not null) url.Append("&sort=").Append(Uri.EscapeDataString(ordenacao));
        if (maxResultados is not null) url.Append("&maxResults=").Append(maxResultados);
        if (indiceInicial is not null) url.Append("&startIndex=").Append(indiceInicial);

        var json = await GetAsync(accessToken, url.ToString(), ct);

        var relatorio = new YoutubeRelatorio();
        foreach (var coluna in json.GetProperty("columnHeaders").EnumerateArray())
        {
            relatorio.Colunas.Add(coluna.GetProperty("name").GetString()!);
        }

        if (json.TryGetProperty("rows", out var linhas))
        {
            foreach (var linha in linhas.EnumerateArray())
            {
                relatorio.Linhas.Add(linha.EnumerateArray().ToArray());
            }
        }

        return relatorio;
    }

    // ─── YouTube Reporting API v1 (relatórios diários em massa) ──────────────

    public async Task<List<YoutubeReportingJob>> ListarJobsAsync(string accessToken, CancellationToken ct)
    {
        var jobs = new List<YoutubeReportingJob>();
        string? pagina = null;
        do
        {
            var url = UrlReporting + "jobs" + (pagina is null ? "" : "?pageToken=" + Uri.EscapeDataString(pagina));
            var json = await GetAsync(accessToken, url, ct);
            if (json.TryGetProperty("jobs", out var itens))
            {
                foreach (var j in itens.EnumerateArray())
                {
                    jobs.Add(new YoutubeReportingJob(
                        j.GetProperty("id").GetString()!,
                        j.TryGetProperty("reportTypeId", out var rt) ? rt.GetString() ?? "" : ""));
                }
            }
            pagina = json.TryGetProperty("nextPageToken", out var np) ? np.GetString() : null;
        }
        while (!string.IsNullOrEmpty(pagina));

        return jobs;
    }

    public async Task<YoutubeReportingJob> CriarJobAsync(string accessToken, string reportTypeId, string nome, CancellationToken ct)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, UrlReporting + "jobs")
        {
            Content = JsonContent.Create(new { reportTypeId, name = nome })
        };
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var resposta = await _http.SendAsync(requisicao, ct);
        var texto = await resposta.Content.ReadAsStringAsync(ct);
        if (!resposta.IsSuccessStatusCode)
        {
            throw new YoutubeApiException(resposta.StatusCode, ExtrairMensagem(texto));
        }

        var json = JsonDocument.Parse(texto).RootElement;
        return new YoutubeReportingJob(json.GetProperty("id").GetString()!, reportTypeId);
    }

    /// <summary>Arquivos do agendamento criados depois de <paramref name="criadosApos"/> (todos, se null).</summary>
    public async Task<List<YoutubeReportingArquivo>> ListarArquivosAsync(
        string accessToken, string jobId, DateTime? criadosApos, CancellationToken ct)
    {
        var arquivos = new List<YoutubeReportingArquivo>();
        string? pagina = null;
        do
        {
            var url = new StringBuilder(UrlReporting).Append("jobs/").Append(Uri.EscapeDataString(jobId)).Append("/reports?pageSize=100");
            if (criadosApos.HasValue)
            {
                url.Append("&createdAfter=").Append(Uri.EscapeDataString(
                    DateTime.SpecifyKind(criadosApos.Value, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)));
            }
            if (pagina is not null) url.Append("&pageToken=").Append(Uri.EscapeDataString(pagina));

            var json = await GetAsync(accessToken, url.ToString(), ct);
            if (json.TryGetProperty("reports", out var itens))
            {
                foreach (var r in itens.EnumerateArray())
                {
                    arquivos.Add(new YoutubeReportingArquivo(
                        r.GetProperty("id").GetString()!,
                        r.GetProperty("startTime").GetDateTime().ToUniversalTime(),
                        r.GetProperty("endTime").GetDateTime().ToUniversalTime(),
                        r.GetProperty("createTime").GetDateTime().ToUniversalTime(),
                        r.GetProperty("downloadUrl").GetString()!));
                }
            }
            pagina = json.TryGetProperty("nextPageToken", out var np) ? np.GetString() : null;
        }
        while (!string.IsNullOrEmpty(pagina));

        return arquivos;
    }

    /// <summary>Baixa o CSV de um relatório.</summary>
    public async Task<string> BaixarArquivoAsync(string accessToken, string url, CancellationToken ct)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, url);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var resposta = await _http.SendAsync(requisicao, ct);
        var texto = await resposta.Content.ReadAsStringAsync(ct);
        if (!resposta.IsSuccessStatusCode)
        {
            throw new YoutubeApiException(resposta.StatusCode, ExtrairMensagem(texto));
        }

        return texto;
    }

    /// <summary>
    /// Confere se o vídeo é Short pelo endereço youtube.com/shorts/ID: Short responde 200,
    /// vídeo comum redireciona para /watch. null = não deu para saber.
    /// </summary>
    public async Task<bool?> EhShortPeloLinkAsync(string videoId, CancellationToken ct)
    {
        try
        {
            using var requisicao = new HttpRequestMessage(HttpMethod.Head, $"https://www.youtube.com/shorts/{videoId}");
            using var resposta = await _sondaShorts.SendAsync(requisicao, ct);
            var codigo = (int)resposta.StatusCode;
            if (codigo == 200) return true;
            if (codigo is >= 300 and < 400)
            {
                var destino = resposta.Headers.Location?.ToString() ?? string.Empty;
                // Redireciona para consentimento de cookies etc.: não dá para concluir
                return destino.Contains("/watch", StringComparison.OrdinalIgnoreCase) ? false : null;
            }
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    // ─── Apoio ────────────────────────────────────────────────────────────────

    private async Task<JsonElement> GetAsync(string accessToken, string url, CancellationToken ct)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, url);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var resposta = await _http.SendAsync(requisicao, ct);
        var texto = await resposta.Content.ReadAsStringAsync(ct);

        if (!resposta.IsSuccessStatusCode)
        {
            throw new YoutubeApiException(resposta.StatusCode, ExtrairMensagem(texto));
        }

        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    private static string? Thumbnail(JsonElement snippet)
    {
        if (!snippet.TryGetProperty("thumbnails", out var thumbs))
        {
            return null;
        }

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
            if (json.TryGetProperty("error", out var erro))
            {
                if (erro.ValueKind == JsonValueKind.String)
                {
                    return json.TryGetProperty("error_description", out var desc)
                        ? $"{erro.GetString()} - {desc.GetString()}"
                        : erro.GetString() ?? texto;
                }

                if (erro.TryGetProperty("message", out var msg))
                {
                    return msg.GetString() ?? texto;
                }
            }
        }
        catch (JsonException)
        {
            // resposta não é JSON
        }

        return texto.Length > 300 ? texto[..300] : texto;
    }
}

/// <summary>
/// Criptografia do refresh token (AES-GCM) e assinatura do "state" do OAuth (HMAC),
/// com chave derivada da configuração (não depende de chaves locais do servidor).
/// </summary>
public class YoutubeProtecao
{
    private readonly byte[] _chaveCripto;
    private readonly byte[] _chaveAssinatura;

    public YoutubeProtecao(IOptions<YoutubeOptions> opcoes, IConfiguration configuracao)
    {
        var segredo = opcoes.Value.ChaveCriptografia;
        if (string.IsNullOrWhiteSpace(segredo))
        {
            segredo = configuracao["Jwt:SecretKey"]
                ?? throw new InvalidOperationException("Configure YouTube:ChaveCriptografia ou Jwt:SecretKey.");
        }

        _chaveCripto = SHA256.HashData(Encoding.UTF8.GetBytes("cultiva-youtube-token|" + segredo));
        _chaveAssinatura = SHA256.HashData(Encoding.UTF8.GetBytes("cultiva-youtube-state|" + segredo));
    }

    public string Proteger(string texto)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var dados = Encoding.UTF8.GetBytes(texto);
        var cifrado = new byte[dados.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(_chaveCripto, 16);
        aes.Encrypt(nonce, dados, cifrado, tag);

        return Convert.ToBase64String([.. nonce, .. tag, .. cifrado]);
    }

    /// <summary>Devolve null se o valor não puder ser lido (chave mudou, dado corrompido).</summary>
    public string? Desproteger(string protegido)
    {
        try
        {
            var bytes = Convert.FromBase64String(protegido);
            var nonce = bytes[..12];
            var tag = bytes[12..28];
            var cifrado = bytes[28..];
            var dados = new byte[cifrado.Length];

            using var aes = new AesGcm(_chaveCripto, 16);
            aes.Decrypt(nonce, cifrado, tag, dados);
            return Encoding.UTF8.GetString(dados);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>State do OAuth: projeto + usuário + validade, assinado. Vale 15 minutos.</summary>
    public string CriarEstado(Guid projetoId, Guid usuarioId)
    {
        var expira = DateTimeOffset.UtcNow.AddMinutes(15).ToUnixTimeSeconds();
        var conteudo = $"{projetoId:N}.{usuarioId:N}.{expira}";
        return conteudo + "." + Assinar(conteudo);
    }

    public (Guid ProjetoId, Guid UsuarioId)? LerEstado(string? estado)
    {
        var partes = estado?.Split('.');
        if (partes is null || partes.Length != 4)
        {
            return null;
        }

        var conteudo = string.Join('.', partes[..3]);
        var esperado = Encoding.ASCII.GetBytes(Assinar(conteudo));
        if (!CryptographicOperations.FixedTimeEquals(esperado, Encoding.ASCII.GetBytes(partes[3])))
        {
            return null;
        }

        if (!long.TryParse(partes[2], out var expira) || DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expira)
        {
            return null;
        }

        return Guid.TryParse(partes[0], out var projetoId) && Guid.TryParse(partes[1], out var usuarioId)
            ? (projetoId, usuarioId)
            : null;
    }

    private string Assinar(string conteudo)
        => Convert.ToBase64String(HMACSHA256.HashData(_chaveAssinatura, Encoding.UTF8.GetBytes(conteudo)))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
