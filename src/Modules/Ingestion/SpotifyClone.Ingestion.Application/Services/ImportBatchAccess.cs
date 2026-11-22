using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;

namespace SpotifyClone.Ingestion.Application.Services;

internal static class ImportBatchAccess
{
    /// <summary>Imports belong to the user who started them; admins see all of them.</summary>
    public static bool CanAccess(Guid requestedBy, ICurrentUser currentUser)
        => currentUser.IsAuthenticated &&
            (requestedBy == currentUser.Id || currentUser.IsInRole(UserRoles.Admin));

    /// <summary>The role the import job acts with: imports are only open to admins and creators.</summary>
    public static string PrimaryRole(ICurrentUser currentUser)
        => currentUser.IsInRole(UserRoles.Admin) ? UserRoles.Admin : UserRoles.Creator;
}
