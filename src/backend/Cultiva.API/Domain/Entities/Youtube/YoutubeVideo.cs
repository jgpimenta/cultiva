namespace Cultiva.API.Domain.Entities.Youtube;

/// <summary>Vídeo do canal do projeto. Os números ficam em <see cref="YoutubeVideoMetrica"/> (histórico).</summary>
public class YoutubeVideo : BaseEntity
{
    public Guid ProjetoId { get; set; }

    /// <summary>Canal de onde o v�deo veio (se o projeto trocar de canal, a lista mostra s� o atual).</summary>
    public string CanalId { get; set; } = string.Empty;

    /// <summary>ID do vídeo no YouTube (ex.: dQw4w9WgXcQ).</summary>
    public string VideoId { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public DateTime DtPostagem { get; set; }
    public int DuracaoSegundos { get; set; }
    public bool EhShort { get; set; }
    public DateTime? DtUltimaColeta { get; set; }

    public Projeto Projeto { get; set; } = null!;
    public ICollection<YoutubeVideoMetrica> Metricas { get; set; } = new List<YoutubeVideoMetrica>();
}
