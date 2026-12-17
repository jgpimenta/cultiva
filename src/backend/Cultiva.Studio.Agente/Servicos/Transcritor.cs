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

    public string? Verificar() =>
        File.Exists(_opcoes.CaminhoModelo) ? null : $"Modelo do Whisper não encontrado em {_opcoes.CaminhoModelo}. Rode o instalador do agente.";

    public async Task<List<Palavra>> TranscreverAsync(string wav, CancellationToken ct)
    {
        if (_fabrica is null)
        {
            _fabrica = WhisperFactory.FromPath(_opcoes.CaminhoModelo);
            // Mostra se está na GPU (CUDA) ou na CPU
            Log.Info($"Whisper carregado: {WhisperFactory.GetRuntimeInfo()}");
        }

        await using var processador = _fabrica.CreateBuilder()
            .WithLanguage(_opcoes.Idioma)
            .WithTokenTimestamps()
            .SplitOnWord()
            .WithMaxSegmentLength(1)
            .WithProbabilities()
            .Build();

        var palavras = new List<Palavra>();
        await using var audio = File.OpenRead(wav);
        await foreach (var s in processador.ProcessAsync(audio, ct))
        {
            var texto = s.Text.Trim();
            if (texto.Length == 0 || texto.StartsWith('[') || texto.StartsWith('(')) continue; // [Música], (risos)
            palavras.Add(new Palavra
            {
                T = texto,
                I = Math.Round(s.Start.TotalSeconds, 3),
                F = Math.Round(Math.Max(s.End.TotalSeconds, s.Start.TotalSeconds + 0.05), 3),
                P = Math.Round(s.Probability, 3)
            });
        }
        return palavras;
    }

    /// <summary>Libera a memória da placa entre tarefas (o NVENC também precisa dela).</summary>
    public void Liberar()
    {
        _fabrica?.Dispose();
        _fabrica = null;
    }

    public void Dispose() => Liberar();
}
