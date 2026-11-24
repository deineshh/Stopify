using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;
using SpotifyClone.Shared.ModuleRequests.Streaming.Media;

namespace SpotifyClone.Ingestion.Application.Jobs.Steps;

/// <summary>
/// The Catalog side of an import: artists, albums, tracks in table order, audio handed to Streaming,
/// and publishing each album once all of its songs are ready. Every change is committed right away,
/// so a run that stops midway continues where it left off.
/// </summary>
public sealed class ImportCatalogStep(
    IIngestionUnitOfWork unit,
    ICatalogModuleIngestionClient catalog,
    IStreamingModuleIngestionClient streaming,
    ILogger<ImportCatalogStep> logger)
{
    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly ICatalogModuleIngestionClient _catalog = catalog;
    private readonly IStreamingModuleIngestionClient _streaming = streaming;
    private readonly ILogger<ImportCatalogStep> _logger = logger;

    public async Task CreateArtistsAsync(
        ImportBatch batch,
        CancellationToken cancellationToken = default)
    {
        HashSet<string> keysInUse = [.. ArtistKeysInUse(batch)];

        foreach (ArtistResolution artist in batch.Artists.Where(a => a.NeedsCreation && keysInUse.Contains(a.Id.Value)))
        {
            Result<Guid> created = await _catalog.CreateArtistAsync(artist.NewName!, cancellationToken);
            if (created.IsSuccess)
            {
                batch.MarkArtistCreated(artist.Id.Value, created.Value);
            }
            else
            {
                FailItemsUsingArtist(batch, artist, ImportFailures.From(
                    ImportFailureStage.Artist,
                    $"Couldn't create the artist \"{artist.DisplayName}\".",
                    created));
            }

            await _unit.CommitAsync(cancellationToken);
        }
    }

    /// <summary>Returns false while an album still waits for its cover to finish converting.</summary>
    public async Task<bool> PrepareAlbumsAsync(
        ImportBatch batch,
        CancellationToken cancellationToken = default)
    {
        bool allPrepared = true;

        foreach (AlbumResolution album in batch.Albums.Where(a => a.Status.IsPending).ToList())
        {
            if (!batch.ItemsOf(album).Any(i => i.IsActive))
            {
                continue;
            }

            allPrepared &= await PrepareAlbumAsync(batch, album, cancellationToken);
            await _unit.CommitAsync(cancellationToken);
        }

        return allPrepared;
    }

    public async Task CreateTracksAsync(
        ImportBatch batch,
        CancellationToken cancellationToken = default)
    {
        // One by one in table order: Catalog appends every new track to the end of its album.
        foreach (ImportItem item in batch.Items.OrderBy(i => i.Position).ToList())
        {
            AlbumResolution album = batch.GetAlbum(item.AlbumKey);
            if (!item.Status.IsDownloaded || !album.Status.IsReady)
            {
                continue;
            }

            await DeleteEarlierTrackAsync(batch, item, cancellationToken);
            await CreateTrackAsync(batch, item, album, cancellationToken);
            await _unit.CommitAsync(cancellationToken);
        }
    }

    public async Task UploadAudioAsync(
        ImportBatch batch,
        CancellationToken cancellationToken = default)
    {
        foreach (ImportItem item in batch.Items.Where(i => i.Status.IsTrackCreated).ToList())
        {
            if (item.LocalFilePath is null || !File.Exists(item.LocalFilePath))
            {
                batch.MarkItemFailed(item.Id, ImportFailures.From(
                    ImportFailureStage.AudioUpload,
                    "The downloaded audio was missing. Retry to download it again.",
                    ImportBatchErrors.AudioMissing));
            }
            else
            {
                Result<Guid> audio = await _streaming.UploadAudioAsync(item.TrackId!.Value, item.LocalFilePath, cancellationToken);
                if (audio.IsSuccess)
                {
                    batch.MarkItemConverting(item.Id, audio.Value);
                }
                else
                {
                    batch.MarkItemFailed(item.Id, ImportFailures.From(
                        ImportFailureStage.AudioUpload,
                        "Couldn't store the audio.",
                        audio));
                }
            }

            await _unit.CommitAsync(cancellationToken);
        }
    }

    public async Task PublishFinishedAlbumsAsync(
        ImportBatch batch,
        CancellationToken cancellationToken = default)
    {
        foreach (AlbumResolution album in batch.Albums.ToList())
        {
            AlbumImportOutcome outcome = batch.EvaluateAlbum(album);
            switch (outcome)
            {
                case AlbumImportOutcome.Publish:
                    await PublishAsync(batch, album, cancellationToken);
                    break;
                case AlbumImportOutcome.LeaveUnpublished:
                    batch.MarkAlbumLeftUnpublished(album.Id.Value);
                    break;
                case AlbumImportOutcome.Skip:
                    batch.MarkAlbumSkipped(album.Id.Value);
                    break;
                default:
                    continue;
            }

            await _unit.CommitAsync(cancellationToken);
        }
    }

    private async Task<bool> PrepareAlbumAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        if (album.NeedsCreation && !await CreateAlbumAsync(batch, album, cancellationToken))
        {
            return true;
        }

        // A published album cannot take new tracks: it is unpublished now and published again at the end.
        if (album.WasPublished && !album.IsUnpublished && !await UnpublishAsync(batch, album, cancellationToken))
        {
            return true;
        }

        if (album.NeedsCover && !album.IsCoverLinked)
        {
            CoverState cover = await LinkCoverAsync(batch, album, cancellationToken);
            if (cover != CoverState.Linked)
            {
                return cover != CoverState.Converting;
            }
        }

        batch.MarkAlbumReady(album.Id.Value);
        return true;
    }

    private async Task<bool> CreateAlbumAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> mainArtistIds;
        try
        {
            mainArtistIds = batch.ResolveArtistIds(album.NewMainArtistKeys);
        }
        catch (UnresolvedImportReferenceDomainException ex)
        {
            ImportDownloadStep.FailActiveItems(batch, album, ImportFailures.From(
                ImportFailureStage.Album,
                $"A main artist of \"{album.DisplayName}\" couldn't be created.",
                ex));
            return false;
        }

        Result<Guid> created = await _catalog.CreateAlbumAsync(album.NewTitle!, mainArtistIds, cancellationToken);
        if (created.IsFailure)
        {
            ImportDownloadStep.FailActiveItems(batch, album, ImportFailures.From(
                ImportFailureStage.Album,
                $"Couldn't create the album \"{album.DisplayName}\".",
                created));
            return false;
        }

        batch.MarkAlbumCreated(album.Id.Value, created.Value);
        return true;
    }

    private async Task<bool> UnpublishAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        Result unpublished = await _catalog.UnpublishAlbumAsync(album.AlbumId!.Value, cancellationToken);
        if (unpublished.IsFailure)
        {
            ImportDownloadStep.FailActiveItems(batch, album, ImportFailures.From(
                ImportFailureStage.Album,
                $"Couldn't open the album \"{album.DisplayName}\" for new songs.",
                unpublished));
            return false;
        }

        batch.MarkAlbumUnpublished(album.Id.Value);
        return true;
    }

    private async Task<CoverState> LinkCoverAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        if (album.CoverImageId is not Guid imageId)
        {
            ImportDownloadStep.FailActiveItems(batch, album, ImportFailures.From(
                ImportFailureStage.Album,
                $"The album \"{album.DisplayName}\" has no cover.",
                ImportBatchErrors.CoverMissing));
            return CoverState.Failed;
        }

        Result<ImageAssetModuleDto> image = await _streaming.GetImageAsync(imageId, cancellationToken);
        if (image.IsSuccess && !image.Value.IsReady)
        {
            return CoverState.Converting;
        }

        Result linked = image.IsFailure
            ? Result.Failure(image.Errors)
            : await _catalog.LinkAlbumCoverAsync(
                album.AlbumId!.Value,
                new CoverImage(imageId, image.Value.Width, image.Value.Height, image.Value.FileType, image.Value.SizeInBytes),
                cancellationToken);
        if (linked.IsFailure)
        {
            ImportDownloadStep.FailActiveItems(batch, album, ImportFailures.From(
                ImportFailureStage.Album,
                $"Couldn't set the cover of \"{album.DisplayName}\".",
                linked));
            return CoverState.Failed;
        }

        batch.MarkAlbumCoverLinked(album.Id.Value);
        return CoverState.Linked;
    }

    private async Task DeleteEarlierTrackAsync(
        ImportBatch batch,
        ImportItem item,
        CancellationToken cancellationToken)
    {
        // A retried song starts with a fresh track; the draft from the failed attempt goes.
        if (item.TrackId is not Guid earlierTrackId)
        {
            return;
        }

        Result deleted = await _catalog.DeleteTrackAsync(earlierTrackId, cancellationToken);
        if (deleted.IsFailure)
        {
            _logger.LogWarning(
                "The draft track {TrackId} of a retried song could not be deleted: {Error}",
                earlierTrackId,
                Describe(deleted));
        }

        batch.MarkItemTrackDeleted(item.Id);
    }

    private async Task CreateTrackAsync(
        ImportBatch batch,
        ImportItem item,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        NewTrack track;
        try
        {
            track = new NewTrack(
                item.Title,
                item.IsExplicit,
                album.AlbumId!.Value,
                batch.ResolveArtistIds(item.MainArtistKeys),
                batch.ResolveArtistIds(item.FeaturedArtistKeys),
                item.GenreIds,
                item.MoodIds);
        }
        catch (UnresolvedImportReferenceDomainException ex)
        {
            batch.MarkItemFailed(item.Id, ImportFailures.From(
                ImportFailureStage.Track,
                "An artist of the song couldn't be created.",
                ex));
            return;
        }

        Result<Guid> created = await _catalog.CreateTrackAsync(track, cancellationToken);
        if (created.IsSuccess)
        {
            batch.MarkItemTrackCreated(item.Id, created.Value);
        }
        else
        {
            batch.MarkItemFailed(item.Id, ImportFailures.From(
                ImportFailureStage.Track,
                "Stopify didn't accept the song's details.",
                created));
        }
    }

    private async Task PublishAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        if (batch.PublishAnywayRequested)
        {
            await RemoveFailedSongsAsync(batch, album, cancellationToken);
        }

        await RemoveLeftoverTracksAsync(batch, album, cancellationToken);

        // Catalog only accepts a release date from now on, so imported albums are released at import time.
        Result published = await _catalog.PublishAlbumAsync(album.AlbumId!.Value, DateTimeOffset.UtcNow, cancellationToken);
        if (published.IsSuccess)
        {
            batch.MarkAlbumPublished(album.Id.Value);
            return;
        }

        _logger.LogWarning(
            "Album {AlbumId} of import {BatchId} could not be published: {Error}",
            album.AlbumId,
            batch.Id.Value,
            Describe(published));
        batch.MarkAlbumPublishFailed(
            album.Id.Value,
            published.Errors.Select(e => new ImportFailureError(e.Code, e.Description)));
    }

    private async Task RemoveFailedSongsAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        foreach (ImportItem item in batch.ItemsOf(album).Where(i => i.Status.IsFailed).ToList())
        {
            await DeleteEarlierTrackAsync(batch, item, cancellationToken);
            batch.MarkItemSkipped(item.Id);
        }
    }

    /// <summary>
    /// Earlier attempts can leave draft tracks behind (a retry whose clean-up didn't go through). On an album
    /// the import created every track is its own, so any track no song of the import holds is such a leftover.
    /// Albums that already existed are left alone: their other tracks belong to the artist.
    /// </summary>
    private async Task RemoveLeftoverTracksAsync(
        ImportBatch batch,
        AlbumResolution album,
        CancellationToken cancellationToken)
    {
        if (album.ExistingAlbumId is not null)
        {
            return;
        }

        Result<CatalogAlbumModuleDto> current = await _catalog.GetAlbumAsync(album.AlbumId!.Value, cancellationToken);
        if (current.IsFailure)
        {
            _logger.LogWarning(
                "The tracks of album {AlbumId} of import {BatchId} could not be read: {Error}",
                album.AlbumId,
                batch.Id.Value,
                Describe(current));
            return;
        }

        var ownTracks = batch.ItemsOf(album)
            .Where(i => i.TrackId is not null)
            .Select(i => i.TrackId!.Value)
            .ToHashSet();
        foreach (Guid leftover in current.Value.TrackIds.Where(id => !ownTracks.Contains(id)))
        {
            Result deleted = await _catalog.DeleteTrackAsync(leftover, cancellationToken);
            if (deleted.IsFailure)
            {
                _logger.LogWarning(
                    "The leftover track {TrackId} of album {AlbumId} could not be deleted: {Error}",
                    leftover,
                    album.AlbumId,
                    Describe(deleted));
            }
        }
    }

    private static IEnumerable<string> ArtistKeysInUse(ImportBatch batch)
    {
        IEnumerable<string> fromItems = batch.Items
            .Where(i => i.IsActive)
            .SelectMany(i => i.MainArtistKeys.Concat(i.FeaturedArtistKeys));

        IEnumerable<string> fromAlbums = batch.Albums
            .Where(a => a.NeedsCreation && batch.ItemsOf(a).Any(i => i.IsActive))
            .SelectMany(a => a.NewMainArtistKeys);

        return fromItems.Concat(fromAlbums);
    }

    private static void FailItemsUsingArtist(ImportBatch batch, ArtistResolution artist, ImportFailure failure)
    {
        string key = artist.Id.Value;
        List<ImportItem> affected = [.. batch.Items.Where(i =>
            i.IsActive &&
            (i.MainArtistKeys.Contains(key) ||
                i.FeaturedArtistKeys.Contains(key) ||
                batch.GetAlbum(i.AlbumKey).NewMainArtistKeys.Contains(key)))];

        foreach (ImportItem item in affected)
        {
            batch.MarkItemFailed(item.Id, failure);
        }
    }

    private static string Describe(Result result)
        => string.Join(" ", result.Errors.Select(e => e.Description));

    private enum CoverState
    {
        Linked = 0,
        Converting = 1,
        Failed = 2,
    }
}
