namespace SpotifyClone.Api.Contracts.v1.Playlists.AddTracks;

public sealed record AddTracksToPlaylistRequest
{
    public required IReadOnlyList<Guid> TrackIds { get; init; }
}
