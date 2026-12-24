using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries.List;

public sealed record ListFollowedArtistsQuery(
    PaginationParams Pagination)
    : IQuery<FollowedArtistList>;
