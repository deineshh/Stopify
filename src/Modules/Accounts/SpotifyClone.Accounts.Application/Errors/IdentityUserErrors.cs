using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Accounts.Application.Errors;

public static class IdentityUserErrors
{
    public static readonly Error CannotChangeOwnRole = new(
        "User.CannotChangeOwnRole",
        "Admins can't change their own role. Another admin can.");

    public static readonly Error NotFound = CommonErrors.NotFound(
        "User", "user");
}
