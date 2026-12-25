namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries;

/// <param name="UserId">Who is followed, or who follows, depending on the list.</param>
public sealed record FollowedUserSummary(
    Guid UserId,
    DateTimeOffset FollowedAtUtc);
