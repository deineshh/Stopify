using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Streaming.Application.Errors;

public static class DownloadErrors
{
    public static readonly Error NotLoggedIn = new(
        "Download.NotLoggedIn",
        "User is not authenticated.");

    public static readonly Error PremiumRequired = new(
        "Download.PremiumRequired",
        "Only users with Premium can download music.");
}
