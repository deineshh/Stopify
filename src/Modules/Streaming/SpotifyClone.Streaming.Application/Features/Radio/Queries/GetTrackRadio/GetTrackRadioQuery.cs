using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Radio.Queries.GetTrackRadio;

/// <summary>
/// Songs to go on with after a Track, without the Track itself. What the current User has just
/// heard comes last. A different mix every time.
/// </summary>
public sealed record GetTrackRadioQuery(
    Guid TrackId)
    : IQuery<RadioTrackIdList>;
