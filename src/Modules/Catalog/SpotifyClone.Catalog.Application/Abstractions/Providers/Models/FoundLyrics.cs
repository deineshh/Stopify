using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

namespace SpotifyClone.Catalog.Application.Abstractions.Providers.Models;

/// <summary>What a lyrics provider knows about a song: its lyrics, or that it is an instrumental.</summary>
/// <param name="Provider">The provider's name, for people to read.</param>
/// <param name="Lines">Lines that lyrics can be made of; none for an instrumental.</param>
public sealed record FoundLyrics(
    string Provider,
    IReadOnlyList<LyricsLine> Lines)
{
    public bool IsInstrumental => Lines.Count == 0;
}
