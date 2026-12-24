using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Streaming.Domain.Services;

/// <summary>A track a radio can play.</summary>
/// <param name="TrackId">The track.</param>
/// <param name="ArtistId">Its first main artist, to keep songs of the same artist apart.</param>
/// <param name="Similarity">How much it has in common with the track the radio is made from.</param>
/// <param name="Plays">How often people play it.</param>
/// <param name="IsJustHeard">The user has just heard it, so it only plays when nothing else is left.</param>
public sealed record RadioCandidate(
    TrackId TrackId,
    Guid ArtistId,
    int Similarity,
    int Plays,
    bool IsJustHeard);
