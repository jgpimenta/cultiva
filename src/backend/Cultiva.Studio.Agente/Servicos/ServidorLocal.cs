using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>
/// API em http://localhost:5180 usada pelo navegador (no mesmo PC): situação do agente e escolha do áudio.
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

        // Mostra pastas do PC: exige origem permitida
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
                        arquivos = Array.Empty<object>()
                    });

                if (!Directory.Exists(raiz)) return Results.NotFound();
                var pastas = new DirectoryInfo(raiz).EnumerateDirectories()
                    .Where(d => !d.Attributes.HasFlag(FileAttributes.Hidden) && !d.Attributes.HasFlag(FileAttributes.System))
                    .OrderBy(d => d.Name)
                    .Select(d => new { nome = d.Name, caminho = d.FullName })
                    .Take(500);
                var arquivos = new DirectoryInfo(raiz).EnumerateFiles()
                    .Where(f => Midias.Aceita(f.Name))
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Select(f => new { nome = f.Name, caminho = f.FullName, tamanho = f.Length, modificadoEm = f.LastWriteTimeUtc })
                    .Take(200);
                return Results.Ok(new { pastas, arquivos });
            }
            catch (UnauthorizedAccessException) { return Results.StatusCode(403); }
        });
    }

    private static bool OrigemPermitida(HttpContext ctx, HashSet<string> origens) =>
        origens.Contains(ctx.Request.Headers.Origin.ToString());
}
