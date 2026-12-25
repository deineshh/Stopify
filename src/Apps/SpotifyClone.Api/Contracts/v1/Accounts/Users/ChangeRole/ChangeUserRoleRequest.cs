namespace SpotifyClone.Api.Contracts.v1.Accounts.Users.ChangeRole;

public sealed record ChangeUserRoleRequest
{
    public required string Role { get; init; }
}
