using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Genres;

public sealed record ListAllGenresModuleRequest
    : IQuery<IReadOnlyList<GenreSharedDto>>;
