using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries;

/// <summary>A mix made for one user.</summary>
/// <param name="Id">Stays the same when the songs change, so links to it go on working.</param>
/// <param name="Type">What kind of mix it is.</param>
/// <param name="Number">Counts the mixes of the same type, from 1.</param>
/// <param name="TrackIds">Its songs, in order.</param>
public sealed record MixDetails(
    Guid Id,
    MixType Type,
    int Number,
    IReadOnlyList<Guid> TrackIds);
