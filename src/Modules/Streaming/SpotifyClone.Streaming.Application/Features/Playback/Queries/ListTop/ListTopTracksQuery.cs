using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListTop;

/// <summary>The Tracks the current User has played the most in the last weeks.</summary>
public sealed record ListTopTracksQuery(
    int Limit)
    : IQuery<TrackPlaysList>;
