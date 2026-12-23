namespace SpotifyClone.Library.Application.Features.SavedAlbums.Queries;

public sealed record SavedAlbumSummary(
    Guid AlbumId,
    DateTimeOffset SavedAtUtc);
