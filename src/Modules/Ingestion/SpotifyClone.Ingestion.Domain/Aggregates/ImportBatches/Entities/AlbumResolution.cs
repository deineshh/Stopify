using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;

/// <summary>
/// How one album name of the batch is resolved. Catalog only publishes albums with a cover,
/// so a new album (or an existing one without a cover) gets one from the user or from YouTube.
/// An album that was already published is unpublished while new songs are added, then published again.
/// </summary>
public sealed class AlbumResolution : Entity<ResolutionKey, string>
{
    public string DisplayName { get; private set; } = null!;
    public Guid? ExistingAlbumId { get; private set; }
    public string? NewTitle { get; private set; }
    public string[] NewMainArtistKeys { get; private set; } = [];
    public bool WasPublished { get; private set; }
    public bool NeedsCover { get; private set; }
    public string? CoverSourceUrl { get; private set; }
    public Guid? CoverImageId { get; private set; }
    public bool IsCoverLinked { get; private set; }
    public bool IsUnpublished { get; private set; }
    public Guid? CreatedAlbumId { get; private set; }
    public AlbumImportStatus Status { get; private set; } = null!;

    /// <summary>Why Catalog refused to publish the album, when it did.</summary>
    public ImportFailureError[] PublishErrors { get; private set; } = [];

    public Guid? AlbumId
        => ExistingAlbumId ?? CreatedAlbumId;

    public bool NeedsCreation
        => ExistingAlbumId is null && CreatedAlbumId is null;

    /// <summary>The album exists in Catalog, is open for new tracks and has a cover.</summary>
    public bool IsPrepared
        => !NeedsCreation && (!WasPublished || IsUnpublished) && (!NeedsCover || IsCoverLinked);

    public bool IsDecided
        => Status.IsPublished || Status.IsSkipped || Status.IsLeftUnpublished || Status.IsPublishFailed;

    public static AlbumResolution ForExisting(
        ResolutionKey key,
        Guid albumId,
        string title,
        bool isPublished,
        bool hasCover,
        AlbumCoverSource cover)
    {
        var album = new AlbumResolution(key, title, cover)
        {
            ExistingAlbumId = albumId,
            WasPublished = isPublished,
            NeedsCover = !hasCover,
        };
        album.EnsureCoverSource();

        return album;
    }

    public static AlbumResolution ForNew(
        ResolutionKey key,
        string title,
        IReadOnlyCollection<string> mainArtistKeys,
        AlbumCoverSource cover)
    {
        ImportBatchRules.ValidateText(title, ImportBatchRules.AlbumTitleMaxLength, "Album title");

        if (mainArtistKeys.Count == 0)
        {
            throw new InvalidImportBatchDomainException(
                $"New album \"{title}\" needs at least one main artist.");
        }

        var album = new AlbumResolution(key, title.Trim(), cover)
        {
            NewTitle = title.Trim(),
            NewMainArtistKeys = [.. mainArtistKeys.Distinct()],
            NeedsCover = true,
        };
        album.EnsureCoverSource();

        return album;
    }

    internal void MarkCreated(Guid albumId)
        => CreatedAlbumId ??= albumId;

    internal void SetCoverImage(Guid imageId)
        => CoverImageId = imageId;

    internal void MarkCoverLinked()
        => IsCoverLinked = true;

    internal void MarkUnpublished()
        => IsUnpublished = true;

    internal void MarkReady()
        => Status = Status.IsPending ? AlbumImportStatus.Ready : Status;

    internal void Reopen()
    {
        if (Status.IsLeftUnpublished || Status.IsPublishFailed)
        {
            Status = IsPrepared ? AlbumImportStatus.Ready : AlbumImportStatus.Pending;
            PublishErrors = [];
        }
    }

    internal void MarkPublished()
    {
        Status = AlbumImportStatus.Published;
        PublishErrors = [];
    }

    internal void MarkPublishFailed(IEnumerable<ImportFailureError> errors)
    {
        Status = AlbumImportStatus.PublishFailed;
        PublishErrors = [.. errors.Take(ImportBatchRules.MaxFailureErrors)];
    }

    internal void MarkLeftUnpublished()
        => Status = AlbumImportStatus.LeftUnpublished;

    internal void MarkSkipped()
        => Status = AlbumImportStatus.Skipped;

    private void EnsureCoverSource()
    {
        if (NeedsCover && CoverImageId is null && string.IsNullOrWhiteSpace(CoverSourceUrl))
        {
            throw new InvalidImportBatchDomainException(
                "This album has no cover yet, so the import needs a cover image or a thumbnail to use.");
        }
    }

    private AlbumResolution(ResolutionKey key, string displayName, AlbumCoverSource cover)
        : base(key)
    {
        DisplayName = displayName;
        CoverSourceUrl = cover.SourceUrl;
        CoverImageId = cover.ImageId;
        Status = AlbumImportStatus.Pending;
    }

    private AlbumResolution()
    {
    }
}
