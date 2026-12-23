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

    public Ffmpeg(OpcoesAgente opcoes) => _opcoes = opcoes;

    public record Midia(decimal Duracao, bool TemAudio);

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

    public async Task<Midia> ProbeAsync(string arquivo, CancellationToken ct)
    {
        var (codigo, saida, erro) = await RodarAsync(_opcoes.CaminhoFfprobe,
            ["-v", "error", "-print_format", "json", "-show_format", "-show_streams", arquivo], ct);
        if (codigo != 0) throw new InvalidOperationException($"Não foi possível ler {Path.GetFileName(arquivo)}: {erro.Trim()}");

        using var doc = JsonDocument.Parse(saida);
        var raiz = doc.RootElement;
        var temAudio = raiz.TryGetProperty("streams", out var s)
            && s.EnumerateArray().Any(x => x.GetProperty("codec_type").GetString() == "audio");
        var duracao = raiz.TryGetProperty("format", out var formato) && formato.TryGetProperty("duration", out var d)
            && decimal.TryParse(d.GetString(), NumberStyles.Float, Inv, out var dur) ? dur : 0;
        return new Midia(Math.Round(duracao, 3), temAudio);
    }

    /// <summary>Áudio mono 16 kHz para o Whisper.</summary>
    public Task ExtrairAudioAsync(string origem, string destino, CancellationToken ct) =>
        RodarOuFalharAsync(["-y", "-hide_banner", "-loglevel", "error", "-i", origem,
            "-vn", "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le", destino], "extrair o áudio", ct);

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
}
