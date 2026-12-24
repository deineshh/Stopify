using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries;

public sealed record FollowedArtistList(
    PagedList<FollowedArtistSummary> FollowedArtists);
