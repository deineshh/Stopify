using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries.GetDetails;

/// <summary>One of the current User's mixes.</summary>
public sealed record GetMixDetailsQuery(
    Guid MixId)
    : IQuery<MixDetails>;
