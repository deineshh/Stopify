using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries.List;

/// <summary>
/// The mixes made for the current User from what they listen to: daily mixes, what they have on
/// repeat and songs to discover. New ones every day, none until the User has played a few songs.
/// </summary>
public sealed record ListMixesQuery
    : IQuery<MixList>;
