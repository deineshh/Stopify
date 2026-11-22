using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Create;

internal sealed class CreateImportBatchCommandHandler(
    IIngestionUnitOfWork unit,
    ICatalogModuleIngestionClient catalog,
    ImportReferenceResolver resolver,
    ICurrentUser currentUser)
    : ICommandHandler<CreateImportBatchCommand, CreateImportBatchCommandResult>
{
    private const string PublishedAlbumStatus = "published";

    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly ICatalogModuleIngestionClient _catalog = catalog;
    private readonly ImportReferenceResolver _resolver = resolver;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<CreateImportBatchCommandResult>> Handle(
        CreateImportBatchCommand request,
        CancellationToken cancellationToken)
    {
        List<AlbumResolution> albums = [];
        foreach (ImportAlbumInput input in request.Albums)
        {
            Result<AlbumResolution> album = await ToAlbumResolutionAsync(input, cancellationToken);
            if (album.IsFailure)
            {
                return Result.Failure<CreateImportBatchCommandResult>(album.Errors);
            }

            albums.Add(album.Value);
        }

        var batch = ImportBatch.Create(
            ImportBatchId.New(),
            UserId.From(_currentUser.Id),
            ImportBatchAccess.PrimaryRole(_currentUser),
            [.. request.Artists.Select(ToArtistResolution)],
            albums,
            [.. request.Items.Select(ToImportItem)]);

        await _unit.ImportBatches.AddAsync(batch, cancellationToken);

        return new CreateImportBatchCommandResult(batch.Id.Value);
    }

    /// <summary>
    /// An existing album is read again from Catalog at Save time: it must still exist, the user must be
    /// allowed to add songs to it, and whether it is published or has a cover decides what the job does.
    /// </summary>
    private async Task<Result<AlbumResolution>> ToAlbumResolutionAsync(
        ImportAlbumInput input,
        CancellationToken cancellationToken)
    {
        var key = ResolutionKey.From(input.Key);
        var cover = new AlbumCoverSource(input.CoverImageId, input.CoverSourceUrl);

        if (input.ExistingAlbumId is not Guid albumId)
        {
            return AlbumResolution.ForNew(key, input.Title, input.NewMainArtistKeys ?? [], cover);
        }

        Result<CatalogAlbumModuleDto> album = await _catalog.GetAlbumAsync(albumId, cancellationToken);
        if (album.IsFailure)
        {
            return Result.Failure<AlbumResolution>(ImportBatchErrors.AlbumNotFound);
        }

        if (!_resolver.CanUse(album.Value.MainArtists))
        {
            return Result.Failure<AlbumResolution>(ImportBatchErrors.AlbumNotUsable);
        }

        return AlbumResolution.ForExisting(
            key,
            albumId,
            album.Value.Title,
            album.Value.Status == PublishedAlbumStatus,
            album.Value.HasCover,
            cover);
    }

    private static ArtistResolution ToArtistResolution(ImportArtistInput input)
        => input.ExistingArtistId is Guid artistId
            ? ArtistResolution.ForExisting(ResolutionKey.From(input.Key), artistId, input.Name)
            : ArtistResolution.ForNew(ResolutionKey.From(input.Key), input.Name);

    private static ImportItem ToImportItem(ImportItemInput input, int position)
        => ImportItem.Create(
            ImportItemId.New(),
            position,
            ImportSource.Create(input.Provider, input.ExternalId),
            new ImportItemDetails(
                input.Title,
                input.MainArtistKeys,
                input.FeaturedArtistKeys,
                input.AlbumKey,
                input.IsExplicit,
                input.GenreIds,
                input.MoodIds));
}
