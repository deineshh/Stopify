using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

/// <summary>Every track, drafts too, whoever asks. Not for answering a request of a user.</summary>
public sealed record ListAllTracksModuleRequest
    : IQuery<IReadOnlyList<TrackSharedDto>>;
