using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Library.Application.Errors;

public static class LibraryErrors
{
    public static readonly Error NotLoggedIn = new(
        "Library.NotLoggedIn",
        "User is not authenticated.");
}
