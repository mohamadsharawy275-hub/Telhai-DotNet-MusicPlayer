using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Telhai.DotNet.PlayerProject.Models;

namespace Telhai.DotNet.PlayerProject.Services;

public class iTunesMetadataService : IiTunesMetadataService
{
    private readonly HttpClient _http;

    public iTunesMetadataService(HttpClient? http = null)
    {
        _http = http ?? new HttpClient();
        _http.Timeout = TimeSpan.FromSeconds(10);
    }

    private sealed class iTunesSearchResponse
    {
        public int ResultCount { get; set; }
        public iTunesTrack[]? Results { get; set; }
    }

    private sealed class iTunesTrack
    {
        public string? TrackName { get; set; }
        public string? ArtistName { get; set; }
        public string? CollectionName { get; set; }
        public string? ArtworkUrl100 { get; set; }
        public string? ArtworkUrl60 { get; set; }
        public string? ArtworkUrl30 { get; set; }
    }

    public async Task<SongMetadata?> SearchAsync(string query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;

        var url = $"https://itunes.apple.com/search?term={Uri.EscapeDataString(query)}&limit=1&media=music&entity=song";
        using var res = await _http.GetAsync(url, ct);
        res.EnsureSuccessStatusCode();

        await using var stream = await res.Content.ReadAsStreamAsync(ct);
        var data = await JsonSerializer.DeserializeAsync<iTunesSearchResponse>(stream, cancellationToken: ct);
        var first = data?.Results is { Length: > 0 } ? data!.Results![0] : null;
        if (first == null) return null;

        return new SongMetadata
        {
            TrackName = first.TrackName ?? "",
            ArtistName = first.ArtistName ?? "",
            AlbumName = first.CollectionName ?? "",
            ArtworkUrl = first.ArtworkUrl100 ?? first.ArtworkUrl60 ?? first.ArtworkUrl30
        };
    }
}
