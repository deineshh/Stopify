using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListMostPlayed;

/// <summary>
/// The Tracks played most, out of <paramref name="TrackIds"/> or (without them) out of all.
/// Ones nobody has played are left out.
/// </summary>
public sealed record ListMostPlayedTracksQuery(
    int Limit,
    IReadOnlyCollection<Guid>? TrackIds = null)
    : IQuery<TrackPlaysList>;
