using MediatR;
using SpotifyClone.Search.Application.Abstractions.Clients;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;
using SpotifyClone.Shared.ModuleRequests.Catalog.Genres;
using SpotifyClone.Shared.ModuleRequests.Catalog.Moods;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Search.Infrastructure.Clients;

/// <summary>Sends module requests to Catalog in process.</summary>
internal sealed class CatalogModuleSearchClient(
    ISender sender)
    : ICatalogModuleSearchClient
{
    private readonly ISender _sender = sender;

    public Task<Result<IReadOnlyList<GenreSharedDto>>> GetAllGenresAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllGenresModuleRequest(), cancellationToken);

    public Task<Result<IReadOnlyList<MoodSharedDto>>> GetAllMoodsAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllMoodsModuleRequest(), cancellationToken);

    public Task<Result<IReadOnlyList<ArtistSharedDto>>> GetAllArtistsAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllArtistsModuleRequest(), cancellationToken);

    public Task<Result<IReadOnlyList<AlbumSharedDto>>> GetAllAlbumsAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllAlbumsModuleRequest(), cancellationToken);

    public Task<Result<IReadOnlyList<TrackSharedDto>>> GetAllTracksAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllTracksModuleRequest(), cancellationToken);
}
