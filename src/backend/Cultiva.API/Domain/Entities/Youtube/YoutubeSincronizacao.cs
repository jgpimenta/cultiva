namespace Cultiva.API.Domain.Entities.Youtube;

/// <summary>Cada clique em "Buscar dados atualizados" gera uma sincronização.</summary>
public class YoutubeSincronizacao : BaseEntity
{
    public Guid ProjetoId { get; set; }
    public Guid UsuarioId { get; set; }
    public int VideosNovos { get; set; }
    public int VideosAtualizados { get; set; }

    /// <summary>Avisos da coleta (métricas que a API não devolveu etc.), um por linha.</summary>
    public string? Avisos { get; set; }

    public Projeto Projeto { get; set; } = null!;
    public ICollection<YoutubeVideoMetrica> Metricas { get; set; } = new List<YoutubeVideoMetrica>();
}
