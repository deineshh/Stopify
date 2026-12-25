using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries.ListIds;

/// <summary>All artists the current user follows, without pages.</summary>
public sealed record ListFollowedArtistIdsQuery
    : IQuery<FollowedArtistIds>;
