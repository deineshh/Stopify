using SpotifyClone.Catalog.Application.Features.Tracks.Queries;

namespace SpotifyClone.Api.Contracts.v1.Streaming.Mixes.GetMix;

public sealed record GetMixResponse(
    Guid Id,
    string Type,
    int Number,
    IEnumerable<TrackSummary> Tracks);
