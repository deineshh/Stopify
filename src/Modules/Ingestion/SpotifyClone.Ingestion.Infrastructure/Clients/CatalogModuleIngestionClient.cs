using MediatR;
using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Ingestion.Infrastructure.Clients;

/// <summary>Sends module requests to Catalog in process; Catalog handles them with its own commands and rules.</summary>
internal sealed class CatalogModuleIngestionClient(
    ISender sender)
    : ICatalogModuleIngestionClient
{
    private readonly ISender _sender = sender;

    public Task<Result<IReadOnlyList<CatalogArtistModuleDto>>> FindArtistsAsync(
        string namePattern,
        int limit,
        CancellationToken cancellationToken = default)
        => _sender.Send(new FindArtistsModuleRequest(namePattern, limit), cancellationToken);

    public Task<Result<IReadOnlyList<CatalogAlbumModuleDto>>> FindAlbumsAsync(
        string titlePattern,
        int limit,
        CancellationToken cancellationToken = default)
        => _sender.Send(new FindAlbumsModuleRequest(titlePattern, limit), cancellationToken);

    public Task<Result<CatalogAlbumModuleDto>> GetAlbumAsync(
        Guid albumId,
        CancellationToken cancellationToken = default)
        => _sender.Send(new GetAlbumModuleRequest(albumId), cancellationToken);

    public Task<Result<Guid>> CreateArtistAsync(
        string name,
        CancellationToken cancellationToken = default)
        => _sender.Send(new CreateArtistModuleRequest(name), cancellationToken);

    public Task<Result<Guid>> CreateAlbumAsync(
        string title,
        IReadOnlyList<Guid> mainArtistIds,
        CancellationToken cancellationToken = default)
        => _sender.Send(new CreateAlbumModuleRequest(title, mainArtistIds), cancellationToken);

    public Task<Result> LinkAlbumCoverAsync(
        Guid albumId,
        CoverImage cover,
        CancellationToken cancellationToken = default)
        => _sender.Send(
            new LinkAlbumCoverModuleRequest(
                albumId,
                cover.ImageId,
                cover.Width,
                cover.Height,
                cover.FileType,
                cover.SizeInBytes),
            cancellationToken);

    public Task<Result> UnpublishAlbumAsync(
        Guid albumId,
        CancellationToken cancellationToken = default)
        => _sender.Send(new UnpublishAlbumModuleRequest(albumId), cancellationToken);

    public Task<Result> PublishAlbumAsync(
        Guid albumId,
        DateTimeOffset releaseDate,
        CancellationToken cancellationToken = default)
        => _sender.Send(new PublishAlbumModuleRequest(albumId, releaseDate), cancellationToken);

    public Task<Result<Guid>> CreateTrackAsync(
        NewTrack track,
        CancellationToken cancellationToken = default)
        => _sender.Send(
            new CreateTrackModuleRequest(
                track.Title,
                track.IsExplicit,
                track.AlbumId,
                track.MainArtistIds,
                track.FeaturedArtistIds,
                track.GenreIds,
                track.MoodIds),
            cancellationToken);

    public Task<Result> DeleteTrackAsync(
        Guid trackId,
        CancellationToken cancellationToken = default)
        => _sender.Send(new DeleteTrackModuleRequest(trackId), cancellationToken);
}
