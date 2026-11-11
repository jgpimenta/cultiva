using System.Text.Json;

namespace CultivaYoutube.API;

public record VideoInfo(string Title, DateTimeOffset PublishedAt, long Views, string Url);

public class YouTubeClient(HttpClient http)
{
    public async Task<string?> GetUploadsPlaylistIdAsync(string handle, CancellationToken ct)
    {
        handle = handle.Trim().TrimStart('@');
        var json = await http.GetFromJsonAsync<JsonElement>(
            $"channels?part=contentDetails&forHandle=@{Uri.EscapeDataString(handle)}", ct);

        if (!json.TryGetProperty("items", out var items) || items.GetArrayLength() == 0)
            return null;

        return items[0].GetProperty("contentDetails")
                       .GetProperty("relatedPlaylists")
                       .GetProperty("uploads").GetString();
    }

    public async Task<List<VideoInfo>> GetLatestVideosAsync(string handle, int max, CancellationToken ct)
    {
        var playlistId = await GetUploadsPlaylistIdAsync(handle, ct);
        if (playlistId is null) return [];

        var playlist = await http.GetFromJsonAsync<JsonElement>(
            $"playlistItems?part=contentDetails&playlistId={playlistId}&maxResults={max}", ct);

        var ids = playlist.GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("contentDetails").GetProperty("videoId").GetString()!)
            .ToList();

        if (ids.Count == 0) return [];

        var videos = await http.GetFromJsonAsync<JsonElement>(
            $"videos?part=snippet,statistics&id={string.Join(',', ids)}", ct);

        return videos.GetProperty("items").EnumerateArray().Select(v =>
        {
            var views = v.GetProperty("statistics").TryGetProperty("viewCount", out var vc)
                ? long.Parse(vc.GetString()!) : 0;
            var id = v.GetProperty("id").GetString();
            return new VideoInfo(
                v.GetProperty("snippet").GetProperty("title").GetString()!,
                v.GetProperty("snippet").GetProperty("publishedAt").GetDateTimeOffset(),
                views,
                $"https://www.youtube.com/watch?v={id}");
        }).ToList();
    }
}
