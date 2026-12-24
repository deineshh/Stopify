namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Queries;

public sealed record SavedPlaylistSummary(
    Guid PlaylistId,
    DateTimeOffset SavedAtUtc);
