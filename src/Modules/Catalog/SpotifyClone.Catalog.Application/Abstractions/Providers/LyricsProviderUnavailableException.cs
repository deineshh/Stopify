namespace SpotifyClone.Catalog.Application.Abstractions.Providers;

/// <summary>The lyrics provider couldn't be reached, or is too busy to answer. Trying again later can help.</summary>
public sealed class LyricsProviderUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
