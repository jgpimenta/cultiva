using System.ComponentModel;

namespace CultivaYoutube.API;

public class YouTubeTools(YouTubeClient yt)
{
    [Description("Retorna os vídeos públicos mais recentes de um canal do YouTube, com título, data de publicação e número de views.")]
    public async Task<List<VideoInfo>> GetLatestVideos(
        [Description("Handle do canal, por exemplo @nomedocanal")] string channelHandle,
        [Description("Quantidade de vídeos, de 1 a 20")] int maxVideos = 10)
    {
        maxVideos = Math.Clamp(maxVideos, 1, 20); // nunca confie no parâmetro que o LLM manda
        return await yt.GetLatestVideosAsync(channelHandle, maxVideos, CancellationToken.None);
    }
}
