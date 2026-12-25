namespace SpotifyClone.Accounts.Application.Features.Accounts.Queries;

public sealed record UserFilterParams(
    IEnumerable<Guid>? Ids = null,
    string? DisplayName = null,
    string? Gender = null);
