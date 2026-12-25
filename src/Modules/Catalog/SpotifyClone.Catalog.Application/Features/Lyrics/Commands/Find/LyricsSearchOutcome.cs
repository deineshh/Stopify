namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;

public enum LyricsSearchOutcome
{
    /// <summary>The track has lyrics now.</summary>
    Found = 0,

    /// <summary>The provider has no lyrics of the track.</summary>
    NotFound = 1,

    /// <summary>The provider didn't answer, so the search has to be made again.</summary>
    ProviderUnavailable = 2,
}
