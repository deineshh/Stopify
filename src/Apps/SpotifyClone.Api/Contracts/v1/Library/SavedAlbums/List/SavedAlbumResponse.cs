using SpotifyClone.Catalog.Application.Features.Albums.Queries;

namespace SpotifyClone.Api.Contracts.v1.Library.SavedAlbums.List;

public sealed record SavedAlbumResponse(
    AlbumSummary Album,
    DateTimeOffset SavedAtUtc);
