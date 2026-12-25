namespace SpotifyClone.Accounts.Application.Features.Accounts.Queries;

public sealed record UsersSharingActivity(
    IReadOnlyList<UserSummary> Users);
