using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowedIds;

/// <summary>Everybody the current user follows, without pages.</summary>
public sealed record ListFollowedUserIdsQuery
    : IQuery<FollowedUserIds>;
