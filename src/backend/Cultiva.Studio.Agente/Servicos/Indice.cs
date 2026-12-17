using System.Collections.Concurrent;
using System.Text.Json;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>
/// Onde estão, neste PC, os arquivos de cada clipe (original, proxy, capa) e as pastas exportadas.
/// O navegador só conhece o ID do clipe; o caminho real nunca sai daqui.
/// </summary>
public class Indice
{
    public record ArquivosClipe(string Original, string Proxy, string Capa, string PastaGravacao);

    private static string Arquivo => Path.Combine(Configuracao.PastaDados, "indice.json");

    private readonly ConcurrentDictionary<Guid, ArquivosClipe> _clipes = new();
    private readonly ConcurrentDictionary<string, byte> _pastasExportadas = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _trava = new();

    private class Dados
    {
        public Dictionary<Guid, ArquivosClipe> Clipes { get; set; } = new();
        public List<string> PastasExportadas { get; set; } = new();
    }

    public Indice()
    {
        try
        {
            if (!File.Exists(Arquivo)) return;
            var d = JsonSerializer.Deserialize<Dados>(File.ReadAllText(Arquivo));
            if (d is null) return;
            foreach (var (k, v) in d.Clipes) _clipes[k] = v;
            foreach (var p in d.PastasExportadas) _pastasExportadas[p] = 0;
        }
        catch (Exception ex) { Log.Erro("Índice local ilegível; começando vazio.", ex); }
    }

    public ArquivosClipe? Obter(Guid clipeId) => _clipes.TryGetValue(clipeId, out var a) ? a : null;

    public void Registrar(Guid clipeId, ArquivosClipe arquivos)
    {
        _clipes[clipeId] = arquivos;
        Salvar();
    }

    public void RegistrarExportacao(string pasta)
    {
        _pastasExportadas[Path.GetFullPath(pasta)] = 0;
        Salvar();
    }

    public bool PastaConhecida(string pasta)
    {
        var p = Path.GetFullPath(pasta).TrimEnd('\\');
        return _pastasExportadas.ContainsKey(p)
            || _clipes.Values.Any(c => string.Equals(Path.GetFullPath(c.PastaGravacao).TrimEnd('\\'), p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Esquece tudo o que estava dentro da pasta da gravação.</summary>
    public void RemoverPasta(string pastaGravacao)
    {
        var p = Path.GetFullPath(pastaGravacao).TrimEnd('\\');
        foreach (var (id, a) in _clipes.ToArray())
            if (string.Equals(Path.GetFullPath(a.PastaGravacao).TrimEnd('\\'), p, StringComparison.OrdinalIgnoreCase))
                _clipes.TryRemove(id, out _);
        foreach (var e in _pastasExportadas.Keys.ToArray())
            if (e.StartsWith(p + "\\", StringComparison.OrdinalIgnoreCase))
                _pastasExportadas.TryRemove(e, out _);
        Salvar();
    }

    private void Salvar()
    {
        lock (_trava)
        {
            try
            {
                Directory.CreateDirectory(Configuracao.PastaDados);
                var d = new Dados { Clipes = new(_clipes), PastasExportadas = _pastasExportadas.Keys.ToList() };
                var tmp = Arquivo + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(d));
                File.Move(tmp, Arquivo, overwrite: true);
            }
            catch (Exception ex) { Log.Erro("Falha ao salvar o índice local.", ex); }
        }
    }
}
