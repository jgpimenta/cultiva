using Whisper.net;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>
/// Transcrição local com Whisper (whisper.cpp). Usa a GPU (CUDA) quando disponível; senão a CPU.
/// Cada segmento devolvido é uma palavra, com início e fim.
/// </summary>
public sealed class Transcritor : IDisposable
{
    private readonly OpcoesAgente _opcoes;
    private WhisperFactory? _fabrica;

    public Transcritor(OpcoesAgente opcoes) => _opcoes = opcoes;

    /// <summary>Motor usado na última carga do modelo ("Cuda", "Cpu"...). Vazio antes de transcrever.</summary>
    public string? Motor { get; private set; }

    public string? Verificar() =>
        File.Exists(_opcoes.CaminhoModelo) ? null : $"Modelo do Whisper não encontrado em {_opcoes.CaminhoModelo}. Rode o instalador do agente.";

    /// <param name="wav">Áudio mono 16 kHz.</param>
    /// <param name="aoAvancar">Recebe até que segundo do áudio já foi transcrito.</param>
    /// <param name="ct">Cancela no meio do áudio.</param>
    public async Task<List<Palavra>> TranscreverAsync(string wav, Func<double, Task> aoAvancar, CancellationToken ct)
    {
        if (_fabrica is null)
        {
            _fabrica = WhisperFactory.FromPath(_opcoes.CaminhoModelo);
            // Mostra se está na GPU (CUDA) ou na CPU
            Motor = Whisper.net.LibraryLoader.RuntimeOptions.LoadedLibrary?.ToString();
            Log.Info($"Whisper carregado ({Motor ?? "motor desconhecido"}): {WhisperFactory.GetRuntimeInfo()}");
        }

        await using var processador = _fabrica.CreateBuilder()
            .WithLanguage(_opcoes.Idioma)
            .WithTokenTimestamps()
            .SplitOnWord()
            .WithMaxSegmentLength(1)
            .Build();

        var palavras = new List<Palavra>();
        await using var audio = File.OpenRead(wav);
        await foreach (var s in processador.ProcessAsync(audio, ct))
        {
            await aoAvancar(s.End.TotalSeconds);
            var texto = s.Text.Trim();
            if (texto.Length == 0 || texto.StartsWith('[') || texto.StartsWith('(')) continue; // [Música], (risos)
            palavras.Add(new Palavra
            {
                T = texto,
                I = Math.Round(s.Start.TotalSeconds, 3),
                F = Math.Round(Math.Max(s.End.TotalSeconds, s.Start.TotalSeconds + 0.05), 3)
            });
        }
        return palavras;
    }

    /// <summary>Libera a memória da placa entre tarefas.</summary>
    public void Liberar()
    {
        _fabrica?.Dispose();
        _fabrica = null;
    }

    public void Dispose() => Liberar();
}
