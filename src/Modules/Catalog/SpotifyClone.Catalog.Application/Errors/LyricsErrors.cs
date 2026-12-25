using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Catalog.Application.Errors;

public static class LyricsErrors
{
    public static readonly Error Invalid = new(
        "Lyrics.Invalid",
        "The specified lyrics are invalid.");

    public static readonly Error NotFound = CommonErrors.NotFound(
        "Lyrics", "Lyrics");

    public static readonly Error ProviderUnavailable = new(
        "Lyrics.ProviderUnavailable",
        "The lyrics provider can't be reached right now. Try again later.");
}
