namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries;

public sealed record FollowedUserIds(
    IReadOnlyList<Guid> UserIds);
