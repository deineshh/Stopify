namespace SpotifyClone.Catalog.Application.Abstractions.Providers.Models;

/// <summary>What a lyrics provider needs to know to recognise a song.</summary>
public sealed record SongToFind(
    string Title,
    IReadOnlyList<string> Artists,
    string? Album,
    TimeSpan? Duration);
