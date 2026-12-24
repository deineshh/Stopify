using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

/// <summary>Every artist, banned ones too, whoever asks. Not for answering a request of a user.</summary>
public sealed record ListAllArtistsModuleRequest
    : IQuery<IReadOnlyList<ArtistSharedDto>>;
