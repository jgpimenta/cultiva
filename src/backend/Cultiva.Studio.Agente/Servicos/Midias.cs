namespace Cultiva.Studio.Agente.Servicos;

/// <summary>Arquivos que o agente aceita para transcrever.</summary>
public static class Midias
{
    private static readonly string[] Audios = [".wav", ".mp3", ".m4a", ".aac", ".flac", ".ogg", ".opus", ".wma"];
    private static readonly string[] Videos = [".mp4", ".mov", ".m4v", ".mts", ".m2ts", ".avi", ".mkv"];

    public static bool Aceita(string nome) => Tem(Audios, nome) || Tem(Videos, nome);

    /// <summary>
    /// Arquivo informado, ou o mais recente da pasta (o último exportado). Áudio tem preferência sobre vídeo.
    /// </summary>
    public static string Escolher(string caminho)
    {
        if (File.Exists(caminho))
            return Aceita(caminho) ? caminho : throw new InvalidOperationException($"Formato não aceito: {Path.GetFileName(caminho)}.");
        if (!Directory.Exists(caminho))
            throw new DirectoryNotFoundException($"Pasta ou arquivo não encontrado neste PC: {caminho}");

        var arquivos = Directory.EnumerateFiles(caminho).Where(Aceita).ToList();
        return arquivos
            .OrderByDescending(a => Tem(Audios, a))
            .ThenByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault()
            ?? throw new InvalidOperationException($"Nenhum áudio ou vídeo encontrado em {caminho}.");
    }

    private static bool Tem(string[] extensoes, string nome) =>
        extensoes.Contains(Path.GetExtension(nome).ToLowerInvariant());
}
