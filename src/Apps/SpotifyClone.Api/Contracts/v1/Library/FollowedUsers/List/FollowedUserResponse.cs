using SpotifyClone.Accounts.Application.Features.Accounts.Queries;

namespace SpotifyClone.Api.Contracts.v1.Library.FollowedUsers.List;

public sealed record FollowedUserResponse(
    UserSummary User,
    DateTimeOffset FollowedAtUtc);
