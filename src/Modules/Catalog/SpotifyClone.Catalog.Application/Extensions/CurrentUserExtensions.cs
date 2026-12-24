using SpotifyClone.Catalog.Domain.Aggregates.Artists;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;

namespace SpotifyClone.Catalog.Application.Extensions;

internal static class CurrentUserExtensions
{
    /// <summary>
    /// Whether the user may change a track or an album: the owner of all its main artists, or an
    /// admin. <paramref name="artists"/> are the main artists the repository found. Banned ones are
    /// never among them, so what they made is up to the admins.
    /// </summary>
    public static bool CanManage(
        this ICurrentUser currentUser,
        IReadOnlyCollection<ArtistId> mainArtists,
        IEnumerable<Artist> artists)
        => currentUser.IsInRole(UserRoles.Admin) ||
            currentUser.IsAuthenticated &&
            artists.Count(a => a.OwnerId?.Value == currentUser.Id) == mainArtists.Count;
}
