using SpotifyClone.Catalog.Application.Models;

namespace SpotifyClone.Api.Contracts.v1.Catalog.Tracks.UpdateLyrics;

public sealed record UpdateTrackLyricsRequest
{
    /// <summary>In the order they are sung. Either every line has a start time (synced lyrics), or none has.</summary>
    public required IEnumerable<LyricsLineDetails> Lines { get; init; }
}
