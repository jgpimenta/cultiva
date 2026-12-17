using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>
/// API em http://localhost:5180 usada pelo navegador (no mesmo PC): player dos proxies, capas e "abrir pasta".
/// Só o site do Cultiva (origens permitidas) pode chamar as rotas que mexem no PC.
/// </summary>
public static class ServidorLocal
{
    public static void Mapear(WebApplication app, OpcoesAgente opcoes)
    {
        var origens = new HashSet<string>(opcoes.OrigensPermitidas.Select(o => o.TrimEnd('/')), StringComparer.OrdinalIgnoreCase);

        // CORS + Private/Local Network Access (o Chrome pergunta antes de um site público falar com o localhost)
        app.Use(async (ctx, proximo) =>
        {
            var origem = ctx.Request.Headers.Origin.ToString();
            if (origem.Length > 0 && origens.Contains(origem))
            {
                ctx.Response.Headers.AccessControlAllowOrigin = origem;
                ctx.Response.Headers.Vary = "Origin";
                ctx.Response.Headers.AccessControlAllowMethods = "GET, POST, OPTIONS";
                ctx.Response.Headers.AccessControlAllowHeaders = "Content-Type, Range";
                ctx.Response.Headers.AccessControlExposeHeaders = "Content-Length, Content-Range, Accept-Ranges";
                ctx.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
            }
            if (HttpMethods.IsOptions(ctx.Request.Method))
            {
                ctx.Response.StatusCode = origem.Length > 0 && origens.Contains(origem) ? 204 : 403;
                return;
            }
            await proximo();
        });

        app.MapGet("/saude", (Estado estado) => Results.Ok(new
        {
            ok = true,
            versao = ApiCliente.Versao,
            conectado = estado.Conectado,
            ocupado = estado.Ocupado,
            status = estado.Texto
        }));

        app.MapGet("/proxy/{id:guid}", (Guid id, Indice indice) =>
            indice.Obter(id) is { } a && File.Exists(a.Proxy)
                ? Results.File(a.Proxy, "video/mp4", enableRangeProcessing: true)
                : Results.NotFound());

        app.MapGet("/capa/{id:guid}", (Guid id, Indice indice) =>
            indice.Obter(id) is { } a && File.Exists(a.Capa)
                ? Results.File(a.Capa, "image/jpeg")
                : Results.NotFound());

        // Rotas que mexem no PC: exigem origem permitida
        app.MapPost("/abrir-pasta", (HttpContext ctx, PedidoPasta pedido, Indice indice) =>
        {
            if (!OrigemPermitida(ctx, origens)) return Results.StatusCode(403);
            if (string.IsNullOrWhiteSpace(pedido.Caminho) || !Directory.Exists(pedido.Caminho)) return Results.NotFound();
            if (!indice.PastaConhecida(pedido.Caminho)) return Results.StatusCode(403);
            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { pedido.Caminho }, UseShellExecute = false });
            return Results.NoContent();
        });

        app.MapGet("/pastas", (HttpContext ctx, string? raiz) =>
        {
            if (!OrigemPermitida(ctx, origens)) return Results.StatusCode(403);
            try
            {
                if (string.IsNullOrWhiteSpace(raiz))
                    return Results.Ok(new
                    {
                        pastas = DriveInfo.GetDrives().Where(d => d.IsReady)
                            .Select(d => new { nome = $"{d.Name} {d.VolumeLabel}".Trim(), caminho = d.RootDirectory.FullName }),
                        videos = 0
                    });

                if (!Directory.Exists(raiz)) return Results.NotFound();
                var pastas = new DirectoryInfo(raiz).EnumerateDirectories()
                    .Where(d => !d.Attributes.HasFlag(FileAttributes.Hidden) && !d.Attributes.HasFlag(FileAttributes.System)
                        && !d.Name.Equals("_studio", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(d => d.Name)
                    .Select(d => new { nome = d.Name, caminho = d.FullName })
                    .Take(500);
                var videos = Directory.EnumerateFiles(raiz)
                    .Count(f => new[] { ".mp4", ".mov", ".m4v", ".mts", ".m2ts", ".avi", ".mkv" }.Contains(Path.GetExtension(f).ToLowerInvariant()));
                return Results.Ok(new { pastas, videos });
            }
            catch (UnauthorizedAccessException) { return Results.StatusCode(403); }
        });
    }

    public record PedidoPasta(string Caminho);

    private static bool OrigemPermitida(HttpContext ctx, HashSet<string> origens) =>
        origens.Contains(ctx.Request.Headers.Origin.ToString());
}
