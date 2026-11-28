using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;

/// <summary>One song of an import, with the IDs it produced so far so every step can be retried safely.</summary>
public sealed class ImportItem : Entity<ImportItemId, Guid>
{
    public int Position { get; private set; }
    public ImportSource Source { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string[] MainArtistKeys { get; private set; } = [];
    public string[] FeaturedArtistKeys { get; private set; } = [];
    public string AlbumKey { get; private set; } = null!;
    public bool IsExplicit { get; private set; }
    public Guid[] GenreIds { get; private set; } = [];
    public Guid[] MoodIds { get; private set; } = [];
    public ImportItemStatus Status { get; private set; } = null!;
    public ImportFailureStage? FailureStage { get; private set; }
    public string? FailureReason { get; private set; }
    public ImportFailureError[] FailureErrors { get; private set; } = [];
    public int Attempts { get; private set; }
    public string? LocalFilePath { get; private set; }
    public Guid? TrackId { get; private set; }
    public Guid? AudioAssetId { get; private set; }
    public DateTimeOffset StatusChangedAt { get; private set; }

    public bool IsActive
        => Status.IsQueued || Status.IsDownloaded || Status.IsTrackCreated || Status.IsConverting;

    private bool FailedOnAudio
        => FailureStage == ImportFailureStage.AudioUpload ||
            FailureStage == ImportFailureStage.AudioLink ||
            FailureStage == ImportFailureStage.Conversion;

    public static ImportItem Create(
        ImportItemId id,
        int position,
        ImportSource source,
        ImportItemDetails details)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(details);

        ImportBatchRules.ValidateText(details.Title, ImportBatchRules.TrackTitleMaxLength, "Song title");

        if (details.MainArtistKeys.Count == 0)
        {
            throw new InvalidImportBatchDomainException(
                $"Song \"{details.Title}\" needs at least one main artist.");
        }

        if (string.IsNullOrWhiteSpace(details.AlbumKey))
        {
            throw new InvalidImportBatchDomainException(
                $"Song \"{details.Title}\" needs an album.");
        }

        return new ImportItem(id, position, source, details);
    }

    internal void MarkDownloaded(string localFilePath)
    {
        EnsureStatus(Status.IsQueued || Status.IsDownloaded);
        ArgumentException.ThrowIfNullOrWhiteSpace(localFilePath);

        LocalFilePath = localFilePath;
        ChangeStatus(ImportItemStatus.Downloaded);
    }

    internal void MarkTrackCreated(Guid trackId)
    {
        EnsureStatus(Status.IsDownloaded);

        TrackId = trackId;
        ChangeStatus(ImportItemStatus.TrackCreated);
    }

    internal void MarkConverting(Guid audioAssetId)
    {
        EnsureStatus(Status.IsTrackCreated);

        AudioAssetId = audioAssetId;
        ChangeStatus(ImportItemStatus.Converting);
    }

    internal void MarkReady()
    {
        EnsureStatus(Status.IsTrackCreated || Status.IsConverting);
        ChangeStatus(ImportItemStatus.Ready);
    }

    internal void MarkFailed(ImportFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        EnsureStatus(IsActive);

        FailureStage = failure.Stage;
        FailureReason = failure.Reason;
        FailureErrors = [.. failure.Errors];
        ChangeStatus(ImportItemStatus.Failed);
    }

    /// <summary>
    /// Starts the song over. A draft track it already created is kept in TrackId,
    /// so the job deletes it before creating a fresh one. The downloaded file is reused,
    /// unless the audio itself was the problem: then it is downloaded again.
    /// </summary>
    internal void ResetForRetry()
    {
        EnsureStatus(Status.IsFailed);

        if (FailedOnAudio)
        {
            LocalFilePath = null;
        }

        Attempts++;
        FailureStage = null;
        FailureReason = null;
        FailureErrors = [];
        AudioAssetId = null;
        ChangeStatus(ImportItemStatus.Queued);
    }

    internal void ClearDeletedTrack()
        => TrackId = null;

    internal void MarkSkipped()
    {
        EnsureStatus(Status.IsFailed);
        ChangeStatus(ImportItemStatus.Skipped);
    }

    internal void ForgetLocalFile()
        => LocalFilePath = null;

    private void EnsureStatus(bool allowed)
    {
        if (!allowed)
        {
            throw new InvalidImportStatusDomainException(
                $"Song \"{Title}\" cannot change state while it is {Status.Value}.");
        }
    }

    private void ChangeStatus(ImportItemStatus status)
    {
        Status = status;
        StatusChangedAt = DateTimeOffset.UtcNow;
    }

    private ImportItem(
        ImportItemId id,
        int position,
        ImportSource source,
        ImportItemDetails details)
        : base(id)
    {
        Position = position;
        Source = source;
        Title = details.Title.Trim();
        MainArtistKeys = [.. details.MainArtistKeys.Distinct()];
        FeaturedArtistKeys = [.. details.FeaturedArtistKeys.Distinct().Except(MainArtistKeys)];
        AlbumKey = details.AlbumKey;
        IsExplicit = details.IsExplicit;
        GenreIds = [.. details.GenreIds.Distinct()];
        MoodIds = [.. details.MoodIds.Distinct()];
        Status = ImportItemStatus.Queued;
        StatusChangedAt = DateTimeOffset.UtcNow;
    }

    private ImportItem()
    {
    }
}
