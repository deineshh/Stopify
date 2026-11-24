using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Events;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;

/// <summary>
/// Everything one Save in the import form submitted: how each artist and album name is resolved,
/// and the ordered songs. It owns no music data: it records what Catalog and Streaming produced,
/// so the import job can stop and continue at any step without creating anything twice.
/// </summary>
public sealed class ImportBatch : AggregateRoot<ImportBatchId, Guid>
{
    private readonly List<ImportItem> _items = [];
    private readonly List<ArtistResolution> _artists = [];
    private readonly List<AlbumResolution> _albums = [];

    public UserId RequestedBy { get; private set; } = null!;
    public string RequestedByRole { get; private set; } = null!;
    public ImportBatchStatus Status { get; private set; } = null!;
    public bool PublishAnywayRequested { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public IReadOnlyCollection<ImportItem> Items => _items;
    public IReadOnlyCollection<ArtistResolution> Artists => _artists;
    public IReadOnlyCollection<AlbumResolution> Albums => _albums;

    public bool IsFinished
        => Status.IsCompleted || Status.IsCancelled;

    public static ImportBatch Create(
        ImportBatchId id,
        UserId requestedBy,
        string requestedByRole,
        IReadOnlyCollection<ArtistResolution> artists,
        IReadOnlyCollection<AlbumResolution> albums,
        IReadOnlyCollection<ImportItem> items)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(requestedBy);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedByRole);

        if (items.Count == 0 || items.Count > ImportBatchRules.MaxItems)
        {
            throw new ImportBatchLimitExceededDomainException(
                $"An import must contain between 1 and {ImportBatchRules.MaxItems} songs.");
        }

        EnsureUniqueKeys(artists.Select(a => a.Id.Value), "artist");
        EnsureUniqueKeys(albums.Select(a => a.Id.Value), "album");

        var batch = new ImportBatch(id, requestedBy, requestedByRole);
        batch._artists.AddRange(artists);
        batch._items.AddRange(items.OrderBy(i => i.Position));

        // Albums no song points at are dropped instead of being created for nothing.
        batch._albums.AddRange(albums.Where(a => items.Any(i => i.AlbumKey == a.Id.Value)));

        batch.EnsureEveryReferenceIsResolved();
        batch.RaiseDomainEvent(new ImportBatchWorkRequestedDomainEvent(id));
        batch.MarkProgressed();

        return batch;
    }

    public ArtistResolution GetArtist(string key)
        => _artists.SingleOrDefault(a => a.Id.Value == key)
            ?? throw new UnresolvedImportReferenceDomainException($"Artist \"{key}\" is not resolved in this import.");

    public AlbumResolution GetAlbum(string key)
        => _albums.SingleOrDefault(a => a.Id.Value == key)
            ?? throw new UnresolvedImportReferenceDomainException($"Album \"{key}\" is not resolved in this import.");

    public ImportItem GetItem(ImportItemId itemId)
        => _items.SingleOrDefault(i => i.Id == itemId)
            ?? throw new InvalidImportBatchDomainException($"Song {itemId.Value} is not part of this import.");

    public IEnumerable<ImportItem> ItemsOf(AlbumResolution album)
        => _items.Where(i => i.AlbumKey == album.Id.Value).OrderBy(i => i.Position);

    /// <summary>Catalog IDs for artist keys; every artist must already exist or have been created.</summary>
    public IReadOnlyList<Guid> ResolveArtistIds(IEnumerable<string> keys)
        => [.. keys.Select(k => GetArtist(k).ArtistId
            ?? throw new UnresolvedImportReferenceDomainException($"Artist \"{k}\" has not been created yet."))];

    public void Start()
    {
        EnsureNotFinished();

        if (!Status.IsRunning)
        {
            Status = ImportBatchStatus.Running;
            MarkProgressed();
        }

        ReopenAlbumsWithSongsInProgress();
    }

    /// <summary>
    /// An album is "left unpublished" only because of failed songs, and only while none of its songs
    /// are in progress. Otherwise the state is stale: a retry reopened the album while a run that
    /// loaded the batch earlier still held the old state, and that run's save put it back. Its songs
    /// would wait forever for the album to open, or it would wait for a decision about nothing.
    /// </summary>
    private void ReopenAlbumsWithSongsInProgress()
    {
        foreach (AlbumResolution album in _albums.Where(a =>
            a.Status.IsLeftUnpublished &&
            (ItemsOf(a).Any(i => i.IsActive) || !ItemsOf(a).Any(i => i.Status.IsFailed))))
        {
            album.Reopen();
            MarkProgressed();
        }
    }

    public void MarkArtistCreated(string key, Guid artistId)
    {
        GetArtist(key).MarkCreated(artistId);
        MarkProgressed();
    }

    public void MarkAlbumCreated(string key, Guid albumId)
    {
        GetAlbum(key).MarkCreated(albumId);
        MarkProgressed();
    }

    public void SetAlbumCover(string key, Guid imageId)
    {
        GetAlbum(key).SetCoverImage(imageId);
        MarkProgressed();
    }

    public void MarkAlbumCoverLinked(string key)
    {
        GetAlbum(key).MarkCoverLinked();
        MarkProgressed();
    }

    public void MarkAlbumUnpublished(string key)
    {
        GetAlbum(key).MarkUnpublished();
        MarkProgressed();
    }

    public void MarkAlbumReady(string key)
    {
        GetAlbum(key).MarkReady();
        MarkProgressed();
    }

    public void MarkItemDownloaded(ImportItemId itemId, string localFilePath)
    {
        GetItem(itemId).MarkDownloaded(localFilePath);
        MarkProgressed();
    }

    public void MarkItemTrackCreated(ImportItemId itemId, Guid trackId)
    {
        GetItem(itemId).MarkTrackCreated(trackId);
        MarkProgressed();
    }

    public void MarkItemTrackDeleted(ImportItemId itemId)
        => GetItem(itemId).ClearDeletedTrack();

    public void MarkItemConverting(ImportItemId itemId, Guid audioAssetId)
    {
        GetItem(itemId).MarkConverting(audioAssetId);
        MarkProgressed();
    }

    public void MarkItemFailed(ImportItemId itemId, ImportFailure failure)
    {
        ImportItem item = GetItem(itemId);
        if (!item.IsActive)
        {
            return;
        }

        item.MarkFailed(failure);
        MarkProgressed();
    }

    /// <summary>Catalog reported the song's track as ready to publish. Returns false when it is not part of this import.</summary>
    public bool MarkItemReady(Guid trackId)
    {
        ImportItem? item = _items.SingleOrDefault(i => i.TrackId == trackId);
        if (item is null || !(item.Status.IsTrackCreated || item.Status.IsConverting))
        {
            return false;
        }

        item.MarkReady();
        MarkProgressed();

        return true;
    }

    public bool MarkItemFailedByTrack(Guid trackId, ImportFailure failure)
    {
        ImportItem? item = _items.SingleOrDefault(i => i.TrackId == trackId);
        if (item is null || !item.IsActive)
        {
            return false;
        }

        item.MarkFailed(failure);
        MarkProgressed();

        return true;
    }

    public bool MarkItemFailedByAudio(Guid audioAssetId, ImportFailure failure)
    {
        ImportItem? item = _items.SingleOrDefault(i => i.AudioAssetId == audioAssetId);
        if (item is null || !item.IsActive)
        {
            return false;
        }

        item.MarkFailed(failure);
        MarkProgressed();

        return true;
    }

    public void ForgetLocalFile(ImportItemId itemId)
        => GetItem(itemId).ForgetLocalFile();

    public void RetryItem(ImportItemId itemId)
    {
        EnsureNotFinished();

        ImportItem item = GetItem(itemId);
        item.ResetForRetry();
        GetAlbum(item.AlbumKey).Reopen();

        Status = ImportBatchStatus.Running;
        RaiseDomainEvent(new ImportBatchWorkRequestedDomainEvent(Id));
        MarkProgressed();
    }

    /// <summary>The user accepts publishing albums without the songs that failed.</summary>
    public void RequestPublishAnyway()
    {
        if (!Status.IsAwaitingPublish)
        {
            throw new InvalidImportStatusDomainException(
                "Only an import waiting for a decision about failed songs can be published anyway.");
        }

        PublishAnywayRequested = true;
        foreach (AlbumResolution album in _albums)
        {
            album.Reopen();
        }

        Status = ImportBatchStatus.Running;
        RaiseDomainEvent(new ImportBatchWorkRequestedDomainEvent(Id));
        MarkProgressed();
    }

    public void MarkItemSkipped(ImportItemId itemId)
    {
        GetItem(itemId).MarkSkipped();
        MarkProgressed();
    }

    /// <summary>Decides what to do with an album from the state of its songs.</summary>
    public AlbumImportOutcome EvaluateAlbum(AlbumResolution album)
    {
        List<ImportItem> items = [.. ItemsOf(album)];
        if (album.IsDecided || items.Exists(i => i.IsActive))
        {
            return AlbumImportOutcome.Waiting;
        }

        if (items.Exists(i => i.Status.IsFailed) && !PublishAnywayRequested)
        {
            return AlbumImportOutcome.LeaveUnpublished;
        }

        // An album that was published before the import is published again with its earlier songs,
        // even when none of the new ones made it.
        bool hasSongs = items.Exists(i => i.Status.IsReady) || album.IsUnpublished;

        return album.Status.IsReady && hasSongs
            ? AlbumImportOutcome.Publish
            : AlbumImportOutcome.Skip;
    }

    public void MarkAlbumPublished(string key)
    {
        GetAlbum(key).MarkPublished();
        MarkProgressed();
    }

    /// <summary>Every song is ready but Catalog refused to publish the album; the user can try again.</summary>
    public void MarkAlbumPublishFailed(string key, IEnumerable<ImportFailureError> errors)
    {
        GetAlbum(key).MarkPublishFailed(errors);
        MarkProgressed();
    }

    public void MarkAlbumLeftUnpublished(string key)
    {
        GetAlbum(key).MarkLeftUnpublished();
        MarkProgressed();
    }

    public void MarkAlbumSkipped(string key)
    {
        GetAlbum(key).MarkSkipped();
        MarkProgressed();
    }

    /// <summary>Completes the batch when every album is done, or waits for the user when a song failed.</summary>
    public void RefreshStatus()
    {
        if (IsFinished)
        {
            return;
        }

        if (_albums.TrueForAll(a => a.Status.IsPublished || a.Status.IsSkipped))
        {
            Status = ImportBatchStatus.Completed;
            CompletedAtUtc = DateTimeOffset.UtcNow;
            MarkProgressed();
            return;
        }

        bool waitingForUser = _albums.Exists(a => a.Status.IsLeftUnpublished || a.Status.IsPublishFailed)
            && !_items.Exists(i => i.IsActive);
        if (waitingForUser && !Status.IsAwaitingPublish)
        {
            Status = ImportBatchStatus.AwaitingPublish;
            MarkProgressed();
        }
    }

    /// <summary>Allowed only before anything was created in Catalog, so cancelling never leaves half an album behind.</summary>
    public void Cancel()
    {
        EnsureNotFinished();

        bool producedSomething = _artists.Exists(a => a.CreatedArtistId is not null)
            || _albums.Exists(a => a.CreatedAlbumId is not null || a.IsUnpublished)
            || _items.Exists(i => i.TrackId is not null);
        if (producedSomething)
        {
            throw new InvalidImportStatusDomainException(
                "This import already created songs in the catalog. Retry the failed songs or publish it anyway instead.");
        }

        Status = ImportBatchStatus.Cancelled;
        CompletedAtUtc = DateTimeOffset.UtcNow;
        MarkProgressed();
    }

    private void EnsureNotFinished()
    {
        if (IsFinished)
        {
            throw new InvalidImportStatusDomainException($"This import is already {Status.Value}.");
        }
    }

    private void EnsureEveryReferenceIsResolved()
    {
        IEnumerable<string> artistKeys = _items
            .SelectMany(i => i.MainArtistKeys.Concat(i.FeaturedArtistKeys))
            .Concat(_albums.SelectMany(a => a.NewMainArtistKeys));

        foreach (string key in artistKeys.Distinct())
        {
            _ = GetArtist(key);
        }

        foreach (string key in _items.Select(i => i.AlbumKey).Distinct())
        {
            _ = GetAlbum(key);
        }
    }

    private void MarkProgressed()
    {
        if (!DomainEvents.OfType<ImportBatchProgressedDomainEvent>().Any())
        {
            RaiseDomainEvent(new ImportBatchProgressedDomainEvent(Id, RequestedBy));
        }
    }

    private static void EnsureUniqueKeys(IEnumerable<string> keys, string what)
    {
        string? duplicate = keys
            .GroupBy(k => k)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .FirstOrDefault();
        if (duplicate is not null)
        {
            throw new InvalidImportBatchDomainException($"The {what} \"{duplicate}\" is resolved twice.");
        }
    }

    private ImportBatch(ImportBatchId id, UserId requestedBy, string requestedByRole)
        : base(id)
    {
        RequestedBy = requestedBy;
        RequestedByRole = requestedByRole;
        Status = ImportBatchStatus.Queued;
    }

    private ImportBatch()
    {
    }
}
