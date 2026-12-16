using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace Cultiva.API.Infrastructure.ExternalServices.Importacao;

/// <summary>O que foi possível obter de um link.</summary>
public abstract record ConteudoDoLink(string Url)
{
    /// <summary>PDF ou imagem (download direto, ou Google Drive público).</summary>
    public sealed record Arquivo(string Url, string NomeArquivo, string ContentType, byte[] Bytes) : ConteudoDoLink(Url);

    /// <summary>Página HTML reduzida a texto, metadados e JSON-LD.</summary>
    public sealed record Pagina(string Url, string Texto) : ConteudoDoLink(Url);

    /// <summary>Não deu para baixar (site bloqueia robôs, exige login etc.). A IA trabalha só com a URL.</summary>
    public sealed record SoUrl(string Url, string Motivo) : ConteudoDoLink(Url);
}

/// <summary>
/// Baixa o conteúdo de um link informado pelo usuário, com proteção contra SSRF:
/// só http/https, só IPs públicos (checado na conexão, inclusive após redirecionamentos),
/// limite de tamanho e tempo.
/// </summary>
public partial class LeitorDeLink
{
    public const string NomeHttpClient = "importacao-link";
    public const long TamanhoMaximo = 15 * 1024 * 1024;
    private const int MaxRedirecionamentos = 5;
    private const int MaxCaracteresPagina = 20_000;

    private readonly IHttpClientFactory _fabrica;
    private readonly ILogger<LeitorDeLink> _logger;

    public LeitorDeLink(IHttpClientFactory fabrica, ILogger<LeitorDeLink> logger)
    {
        _fabrica = fabrica;
        _logger = logger;
    }

    /// <summary>Handler usado pelo HttpClient nomeado (registrado no Program.cs).</summary>
    public static SocketsHttpHandler CriarHandler() => new()
    {
        AllowAutoRedirect = false, // redirecionamentos seguidos à mão, um a um
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        UseCookies = true,
        ConnectCallback = async (ctx, ct) =>
        {
            var host = ctx.DnsEndPoint.Host;
            var ips = IPAddress.TryParse(host, out var literal)
                ? [literal]
                : await Dns.GetHostAddressesAsync(host, ct);

            var permitido = ips.FirstOrDefault(EhIpPublico)
                ?? throw new HttpRequestException($"Endereço não permitido: {host}.");

            var socket = new Socket(permitido.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(permitido, ctx.DnsEndPoint.Port), ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    };

    public async Task<ConteudoDoLink> LerAsync(string link, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(link.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Link inválido. Use um endereço que comece com http:// ou https://.");

        var original = uri.ToString();
        var direto = TraduzirGoogleDrive(uri);
        var ehGoogle = direto is not null;
        if (direto is not null) uri = direto;

        try
        {
            var http = _fabrica.CreateClient(NomeHttpClient);
            using var resp = await BaixarSeguindoRedirecionamentosAsync(http, uri, ct);

            if (!resp.IsSuccessStatusCode)
            {
                return ehGoogle
                    ? throw new InvalidOperationException(
                        "Não consegui baixar o arquivo do Google Drive. Deixe o compartilhamento como \"Qualquer pessoa com o link\" ou faça o upload do arquivo.")
                    : new ConteudoDoLink.SoUrl(original, $"o site respondeu {(int)resp.StatusCode}");
            }

            var tipo = resp.Content.Headers.ContentType?.MediaType?.ToLowerInvariant() ?? "";
            var bytes = await LerComLimiteAsync(resp.Content, ct);
            var nome = resp.Content.Headers.ContentDisposition?.FileNameStar
                ?? resp.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                ?? Path.GetFileName(uri.AbsolutePath);

            // Tipo pelo conteúdo quando o servidor manda octet-stream
            tipo = TipoPorAssinatura(bytes) ?? tipo;

            if (tipo == "application/pdf" || tipo.StartsWith("image/"))
                return new ConteudoDoLink.Arquivo(original, string.IsNullOrWhiteSpace(nome) ? "documento" : nome, tipo, bytes);

            if (ehGoogle)
                throw new InvalidOperationException(
                    "O Google Drive devolveu uma página em vez do arquivo. Deixe o compartilhamento como \"Qualquer pessoa com o link\" ou faça o upload.");

            if (tipo.Contains("html") || tipo.StartsWith("text/"))
            {
                var html = DecodificarTexto(bytes, resp.Content.Headers.ContentType?.CharSet);
                var texto = ExtrairTextoDeHtml(html, original);
                return texto.Length < 200
                    ? new ConteudoDoLink.SoUrl(original, "a página veio quase vazia (provável bloqueio de robôs)")
                    : new ConteudoDoLink.Pagina(original, texto);
            }

            throw new InvalidOperationException($"Tipo de conteúdo não suportado no link ({tipo}). Use PDF, imagem ou página web.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Falha ao baixar {Url}", original);
            if (ehGoogle)
                throw new InvalidOperationException("Não consegui acessar o Google Drive. Tente de novo ou faça o upload do arquivo.");
            return new ConteudoDoLink.SoUrl(original, "não foi possível acessar o site");
        }
    }

    // ------------------------------------------------------------------------- Google Drive

    /// <summary>Converte links de visualização do Drive/Docs em download direto (arquivo público).</summary>
    private static Uri? TraduzirGoogleDrive(Uri uri)
    {
        var host = uri.Host.ToLowerInvariant();

        if (host == "drive.google.com")
        {
            var id = DriveIdNoCaminho().Match(uri.AbsolutePath) is { Success: true } m
                ? m.Groups[1].Value
                : HttpUtility.ParseQueryString(uri.Query)["id"];

            return string.IsNullOrWhiteSpace(id)
                ? null
                : new Uri($"https://drive.usercontent.google.com/download?id={Uri.EscapeDataString(id)}&export=download&confirm=t");
        }

        if (host == "docs.google.com" && DocsIdNoCaminho().Match(uri.AbsolutePath) is { Success: true } d)
        {
            var tipo = d.Groups[1].Value;
            var id = Uri.EscapeDataString(d.Groups[2].Value);
            return tipo == "presentation"
                ? new Uri($"https://docs.google.com/presentation/d/{id}/export/pdf")
                : new Uri($"https://docs.google.com/{tipo}/d/{id}/export?format=pdf");
        }

        return null;
    }

    [GeneratedRegex(@"/file/d/([A-Za-z0-9_-]+)")]
    private static partial Regex DriveIdNoCaminho();

    [GeneratedRegex(@"^/(document|spreadsheets|presentation)/d/([A-Za-z0-9_-]+)")]
    private static partial Regex DocsIdNoCaminho();

    // ------------------------------------------------------------------------- HTTP

    private static async Task<HttpResponseMessage> BaixarSeguindoRedirecionamentosAsync(HttpClient http, Uri uri, CancellationToken ct)
    {
        for (var i = 0; ; i++)
        {
            var req = new HttpRequestMessage(HttpMethod.Get, uri);
            req.Headers.TryAddWithoutValidation("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
            req.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/pdf,image/*;q=0.9,*/*;q=0.8");
            req.Headers.TryAddWithoutValidation("Accept-Language", "pt-BR,pt;q=0.9,en;q=0.8");

            var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

            var status = (int)resp.StatusCode;
            if (status is < 300 or >= 400 || resp.Headers.Location is null)
                return resp;

            resp.Dispose();
            if (i >= MaxRedirecionamentos)
                throw new HttpRequestException("Redirecionamentos demais.");

            var proximo = resp.Headers.Location.IsAbsoluteUri ? resp.Headers.Location : new Uri(uri, resp.Headers.Location);
            if (proximo.Scheme != Uri.UriSchemeHttp && proximo.Scheme != Uri.UriSchemeHttps)
                throw new HttpRequestException("Redirecionamento para esquema não permitido.");
            uri = proximo;
        }
    }

    private static async Task<byte[]> LerComLimiteAsync(HttpContent conteudo, CancellationToken ct)
    {
        if (conteudo.Headers.ContentLength > TamanhoMaximo)
            throw new InvalidOperationException("O arquivo do link passa de 15 MB.");

        await using var stream = await conteudo.ReadAsStreamAsync(ct);
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int lidos;
        while ((lidos = await stream.ReadAsync(buffer, ct)) > 0)
        {
            ms.Write(buffer, 0, lidos);
            if (ms.Length > TamanhoMaximo)
                throw new InvalidOperationException("O arquivo do link passa de 15 MB.");
        }
        return ms.ToArray();
    }

    /// <summary>Confere os primeiros bytes (PDF, JPEG, PNG, GIF, WEBP).</summary>
    public static string? TipoPorAssinatura(byte[] b)
    {
        if (b.Length < 12) return null;
        if (b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46) return "application/pdf";
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46) return "image/gif";
        if (b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 &&
            b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return "image/webp";
        return null;
    }

    private static bool EhIpPublico(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any)) return false;

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return !(b[0] == 0 || b[0] == 10 || b[0] == 127 ||
                     (b[0] == 100 && b[1] >= 64 && b[1] <= 127) ||   // CGNAT
                     (b[0] == 169 && b[1] == 254) ||                  // link-local / metadata de nuvem
                     (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
                     (b[0] == 192 && b[1] == 168) ||
                     b[0] >= 224);                                     // multicast/reservado
        }

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var b = ip.GetAddressBytes();
            return !(ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast ||
                     (b[0] & 0xFE) == 0xFC);                          // fc00::/7 (unique local)
        }

        return false;
    }

    // ------------------------------------------------------------------------- HTML

    private static string DecodificarTexto(byte[] bytes, string? charset)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(charset))
                return Encoding.GetEncoding(charset.Trim('"')).GetString(bytes);
        }
        catch (ArgumentException) { /* charset desconhecido: cai no UTF-8 */ }
        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>Título, metatags (og:, description), JSON-LD e texto visível, nessa ordem.</summary>
    private static string ExtrairTextoDeHtml(string html, string url)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"URL: {url}");

        if (Titulo().Match(html) is { Success: true } t)
            sb.AppendLine($"Título: {Limpar(t.Groups[1].Value)}");

        foreach (Match m in MetaTag().Matches(html))
        {
            var tag = m.Value;
            var nome = AtributoMeta().Match(tag) is { Success: true } n ? n.Groups[2].Value : null;
            var valor = ConteudoMeta().Match(tag) is { Success: true } c ? c.Groups[1].Value : null;
            if (nome is null || valor is null) continue;
            if (nome.StartsWith("og:") || nome.StartsWith("twitter:") || nome is "description" or "keywords" || nome.Contains("geo"))
                sb.AppendLine($"meta {nome}: {Limpar(valor)}");
        }

        foreach (Match m in JsonLd().Matches(html))
            sb.AppendLine($"JSON-LD: {m.Groups[1].Value.Trim()}");

        var corpo = RemoverBlocos().Replace(html, " ");
        corpo = Tags().Replace(corpo, " ");
        sb.AppendLine("Texto da página:");
        sb.AppendLine(Limpar(corpo));

        var texto = sb.ToString();
        return texto.Length > MaxCaracteresPagina ? texto[..MaxCaracteresPagina] : texto;
    }

    private static string Limpar(string s) => Espacos().Replace(WebUtility.HtmlDecode(s), " ").Trim();

    [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Titulo();

    [GeneratedRegex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex MetaTag();

    [GeneratedRegex(@"(property|name|itemprop)\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex AtributoMeta();

    [GeneratedRegex(@"content\s*=\s*[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ConteudoMeta();

    [GeneratedRegex(@"<script[^>]*application/ld\+json[^>]*>(.*?)</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex JsonLd();

    [GeneratedRegex(@"<(script|style|noscript|svg|head)\b.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex RemoverBlocos();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacos();
}
