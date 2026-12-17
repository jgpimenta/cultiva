using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>Chamadas ao ffmpeg/ffprobe. Os originais nunca são alterados.</summary>
public class Ffmpeg
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly OpcoesAgente _opcoes;
    private bool? _temNvenc;

    public Ffmpeg(OpcoesAgente opcoes) => _opcoes = opcoes;

    public record Midia(decimal Duracao, int Largura, int Altura, decimal Fps, bool TemAudio, DateTime? Criacao);

    public async Task<string?> VerificarAsync(CancellationToken ct)
    {
        try
        {
            var (codigo, _, _) = await RodarAsync(_opcoes.CaminhoFfmpeg, ["-hide_banner", "-version"], ct);
            var (codigo2, _, _) = await RodarAsync(_opcoes.CaminhoFfprobe, ["-hide_banner", "-version"], ct);
            return codigo == 0 && codigo2 == 0 ? null : "ffmpeg/ffprobe não responderam.";
        }
        catch (Exception ex)
        {
            Log.Erro("ffmpeg não encontrado.", ex);
            return "ffmpeg não encontrado neste PC. Rode o instalador do agente (deploy\\instalar-agente-studio.ps1).";
        }
    }

    /// <summary>NVENC (placa NVIDIA) quando disponível; senão libx264.</summary>
    public async Task<bool> TemNvencAsync(CancellationToken ct)
    {
        if (_temNvenc is { } t) return t;
        try
        {
            // Teste real: codifica 1 quadro preto (a lista de encoders não garante que o driver aceite)
            var (codigo, _, _) = await RodarAsync(_opcoes.CaminhoFfmpeg,
                ["-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=c=black:s=256x256:d=0.1",
                 "-frames:v", "1", "-c:v", "h264_nvenc", "-f", "null", "-"], ct);
            _temNvenc = codigo == 0;
        }
        catch { _temNvenc = false; }
        Log.Info($"NVENC disponível: {_temNvenc}");
        return _temNvenc.Value;
    }

    public async Task<Midia> ProbeAsync(string arquivo, CancellationToken ct)
    {
        var (codigo, saida, erro) = await RodarAsync(_opcoes.CaminhoFfprobe,
            ["-v", "error", "-print_format", "json", "-show_format", "-show_streams", arquivo], ct);
        if (codigo != 0) throw new InvalidOperationException($"ffprobe falhou em {Path.GetFileName(arquivo)}: {erro.Trim()}");

        using var doc = JsonDocument.Parse(saida);
        var raiz = doc.RootElement;
        var streams = raiz.TryGetProperty("streams", out var s) ? s.EnumerateArray().ToList() : new();
        var video = streams.FirstOrDefault(x => x.GetProperty("codec_type").GetString() == "video");
        var temAudio = streams.Any(x => x.GetProperty("codec_type").GetString() == "audio");

        int largura = 0, altura = 0;
        decimal fps = 0;
        if (video.ValueKind == JsonValueKind.Object)
        {
            largura = video.TryGetProperty("width", out var w) ? w.GetInt32() : 0;
            altura = video.TryGetProperty("height", out var h) ? h.GetInt32() : 0;
            fps = Fracao(video.TryGetProperty("avg_frame_rate", out var f) ? f.GetString() : null);
            if (fps == 0) fps = Fracao(video.TryGetProperty("r_frame_rate", out var r) ? r.GetString() : null);
            if (Math.Abs(Rotacao(video)) % 180 == 90) (largura, altura) = (altura, largura);
        }

        decimal duracao = 0;
        DateTime? criacao = null;
        if (raiz.TryGetProperty("format", out var formato))
        {
            if (formato.TryGetProperty("duration", out var d) && decimal.TryParse(d.GetString(), NumberStyles.Float, Inv, out var dur))
                duracao = dur;
            if (formato.TryGetProperty("tags", out var tags) && tags.TryGetProperty("creation_time", out var ctag)
                && DateTime.TryParse(ctag.GetString(), Inv, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var dt)
                && dt.Year > 2000)
                criacao = dt;
        }
        criacao ??= File.GetLastWriteTimeUtc(arquivo);

        return new Midia(Math.Round(duracao, 3), largura, altura, Math.Round(fps, 3), temAudio, criacao);
    }

    public async Task GerarProxyAsync(string origem, string destino, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        var tmp = destino + ".parcial.mp4";
        var args = new List<string> { "-y", "-hide_banner", "-loglevel", "error", "-i", origem, "-vf", "scale=-2:540", "-pix_fmt", "yuv420p" };
        args.AddRange(await TemNvencAsync(ct)
            ? ["-c:v", "h264_nvenc", "-preset", "p4", "-cq", "30"]
            : ["-c:v", "libx264", "-preset", "veryfast", "-crf", "28"]);
        args.AddRange(["-c:a", "aac", "-b:a", "96k", "-ac", "2", "-movflags", "+faststart", tmp]);
        await RodarOuFalharAsync(args, "gerar o proxy", ct);
        File.Move(tmp, destino, overwrite: true);
    }

    public async Task GerarCapaAsync(string origem, decimal duracao, string destino, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        var instante = Math.Min(1m, duracao / 2).ToString("0.###", Inv);
        await RodarOuFalharAsync(["-y", "-hide_banner", "-loglevel", "error", "-ss", instante, "-i", origem,
            "-frames:v", "1", "-vf", "scale=320:-2", "-q:v", "4", destino], "gerar a capa", ct);
    }

    /// <summary>Áudio mono 16 kHz para o Whisper.</summary>
    public Task ExtrairAudioAsync(string origem, string destino, CancellationToken ct) =>
        RodarOuFalharAsync(["-y", "-hide_banner", "-loglevel", "error", "-i", origem,
            "-vn", "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le", destino], "extrair o áudio", ct);

    /// <summary>Renderiza um item da sequência: junta os trechos mantidos, normaliza o volume e enquadra em 9:16.</summary>
    public async Task RenderizarAsync(ItemExportar item, string destino, bool vertical, bool normalizarVolume, CancellationToken ct)
    {
        var midia = await ProbeAsync(item.Origem, ct);
        var trechos = item.Manter.Where(m => m.Length == 2 && m[1] > m[0]).OrderBy(m => m[0]).ToList();
        if (trechos.Count == 0) throw new InvalidOperationException($"{item.Arquivo}: nada para renderizar.");

        // Busca rápida até perto do primeiro trecho; os tempos passam a ser relativos a esse ponto
        var inicioBusca = Math.Max(0, trechos[0][0] - 2);
        var duracaoLida = trechos[^1][1] - inicioBusca + 1;

        var filtro = new StringBuilder();
        for (var k = 0; k < trechos.Count; k++)
        {
            var a = N(trechos[k][0] - inicioBusca);
            var b = N(trechos[k][1] - inicioBusca);
            filtro.Append($"[0:v]trim=start={a}:end={b},setpts=PTS-STARTPTS[v{k}];");
            if (midia.TemAudio) filtro.Append($"[0:a]atrim=start={a}:end={b},asetpts=PTS-STARTPTS[a{k}];");
        }
        for (var k = 0; k < trechos.Count; k++)
            filtro.Append(midia.TemAudio ? $"[v{k}][a{k}]" : $"[v{k}]");
        filtro.Append($"concat=n={trechos.Count}:v=1:a={(midia.TemAudio ? 1 : 0)}[vc]{(midia.TemAudio ? "[ac]" : "")};");

        var horizontal = midia.Largura >= midia.Altura;
        if (vertical && horizontal)
        {
            var x = N(Math.Clamp(item.EnquadramentoX, 0, 1));
            filtro.Append($"[vc]crop=ih*9/16:ih:(iw-ih*9/16)*{x}:0,scale=1080:1920,setsar=1[vo]");
        }
        else if (vertical)
            filtro.Append("[vc]scale=1080:1920:force_original_aspect_ratio=decrease,pad=1080:1920:(ow-iw)/2:(oh-ih)/2,setsar=1[vo]");
        else
            filtro.Append("[vc]null[vo]");

        if (midia.TemAudio)
            filtro.Append(normalizarVolume ? ";[ac]loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000[ao]" : ";[ac]anull[ao]");

        var args = new List<string>
        {
            "-y", "-hide_banner", "-loglevel", "error",
            "-ss", N(inicioBusca), "-t", N(duracaoLida), "-i", item.Origem,
            "-filter_complex", filtro.ToString(), "-map", "[vo]"
        };
        if (midia.TemAudio) args.AddRange(["-map", "[ao]", "-c:a", "aac", "-b:a", "320k"]);
        args.AddRange(await TemNvencAsync(ct)
            ? ["-c:v", "h264_nvenc", "-preset", "p5", "-cq", "19", "-b:v", "0"]
            : ["-c:v", "libx264", "-preset", "medium", "-crf", "18"]);
        args.AddRange(["-pix_fmt", "yuv420p", "-fps_mode", "cfr"]);
        if (midia.Fps > 0) args.AddRange(["-r", N(midia.Fps)]);

        var tmp = destino + ".parcial.mp4";
        args.AddRange(["-movflags", "+faststart", tmp]);
        await RodarOuFalharAsync(args, $"renderizar {item.Arquivo}", ct);
        File.Move(tmp, destino, overwrite: true);
    }

    // ── Processo ────────────────────────────────────────────────────────────

    private async Task RodarOuFalharAsync(List<string> args, string acao, CancellationToken ct)
    {
        var (codigo, _, erro) = await RodarAsync(_opcoes.CaminhoFfmpeg, args, ct);
        if (codigo != 0)
        {
            var ultimas = string.Join(" ", erro.Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(3)).Trim();
            throw new InvalidOperationException($"ffmpeg não conseguiu {acao}: {ultimas}");
        }
    }

    public static async Task<(int Codigo, string Saida, string Erro)> RodarAsync(string exe, IEnumerable<string> args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"Não foi possível iniciar {exe}.");
        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { /* pode já ter terminado */ }

        var saida = p.StandardOutput.ReadToEndAsync(ct);
        var erro = p.StandardError.ReadToEndAsync(ct);
        try
        {
            await p.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); } catch { }
            throw;
        }
        return (p.ExitCode, await saida, await erro);
    }

    private static string N(decimal d) => d.ToString("0.###", Inv);

    private static decimal Fracao(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return 0;
        var partes = texto.Split('/');
        if (partes.Length == 2 && decimal.TryParse(partes[0], NumberStyles.Float, Inv, out var a)
            && decimal.TryParse(partes[1], NumberStyles.Float, Inv, out var b) && b != 0)
            return a / b;
        return decimal.TryParse(texto, NumberStyles.Float, Inv, out var v) ? v : 0;
    }

    private static int Rotacao(JsonElement video)
    {
        if (video.TryGetProperty("tags", out var tags) && tags.TryGetProperty("rotate", out var r)
            && int.TryParse(r.GetString(), out var rot))
            return rot;
        if (video.TryGetProperty("side_data_list", out var sd))
            foreach (var item in sd.EnumerateArray())
                if (item.TryGetProperty("rotation", out var ro) && ro.TryGetInt32(out var rot2))
                    return rot2;
        return 0;
    }
}
