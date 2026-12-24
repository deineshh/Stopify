using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Moods;

public sealed record ListAllMoodsModuleRequest
    : IQuery<IReadOnlyList<MoodSharedDto>>;
