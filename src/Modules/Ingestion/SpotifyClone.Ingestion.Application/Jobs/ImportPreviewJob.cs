using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions.Data;
using SpotifyClone.Ingestion.Application.Abstractions.Providers;
using SpotifyClone.Ingestion.Application.Abstractions.Providers.Models;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;
using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;

namespace SpotifyClone.Ingestion.Application.Jobs;

/// <summary>
/// Reads the pasted links: lists the videos (a playlist becomes many), reads each video's metadata
/// in parallel and saves the preview after every row so the form fills in as rows arrive. At the end
/// it adds the duplicate warnings and how every artist and album name matches the catalog.
/// </summary>
public sealed class ImportPreviewJob(
    IEnumerable<IMetadataProvider> providers,
    IImportPreviewStore previewStore,
    IImportBatchReadService readService,
    ImportReferenceResolver resolver,
    IIngestionNotificationClient notifications,
    ICurrentUser currentUser,
    ILogger<ImportPreviewJob> logger)
{
    private const int MaxParallelReads = 4;

    private readonly IReadOnlyList<IMetadataProvider> _providers = [.. providers];
    private readonly IImportPreviewStore _previewStore = previewStore;
    private readonly IImportBatchReadService _readService = readService;
    private readonly ImportReferenceResolver _resolver = resolver;
    private readonly IIngestionNotificationClient _notifications = notifications;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly ILogger<ImportPreviewJob> _logger = logger;

    public async Task ProcessAsync(
        Guid previewId,
        string[] urls,
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        _currentUser.SetUser(userId, role, false);

        var progress = new PreviewProgress(previewId, userId);
        List<ListedEntry> entries = await ListEntriesAsync(urls, progress, cancellationToken);

        using var saveGate = new SemaphoreSlim(1, 1);
        await Parallel.ForEachAsync(
            entries,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelReads, CancellationToken = cancellationToken },
            async (entry, token) =>
            {
                await ReadEntryAsync(entry, progress, token);

                await saveGate.WaitAsync(token);
                try
                {
                    await SaveAsync(progress, ImportPreviewDetails.Reading, null, token);
                }
                finally
                {
                    saveGate.Release();
                }
            });

        await FinishAsync(progress, cancellationToken);
    }

    private async Task<List<ListedEntry>> ListEntriesAsync(
        string[] urls,
        PreviewProgress progress,
        CancellationToken cancellationToken)
    {
        List<ListedEntry> entries = [];
        HashSet<string> seen = [];

        foreach (string url in urls)
        {
            IMetadataProvider? provider = _providers.FirstOrDefault(p => p.CanHandle(new Uri(url)));
            if (provider is null)
            {
                progress.AddError(url, "This link is not supported.");
                continue;
            }

            try
            {
                SourceListing listing = await provider.ListAsync(new Uri(url), cancellationToken);
                entries.AddRange(listing.Entries
                    .Where(e => seen.Add($"{provider.Provider}:{e.ExternalId}"))
                    .Select(e => new ListedEntry(provider, e, 0)));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reading the link {Url} failed.", url);
                progress.AddError(url, "This link could not be read. It may be private or removed.");
            }
        }

        return [.. entries.Select((e, index) => e with { Order = index })];
    }

    private async Task ReadEntryAsync(
        ListedEntry entry,
        PreviewProgress progress,
        CancellationToken cancellationToken)
    {
        try
        {
            SourceTrackMetadata track = await entry.Provider.ReadTrackAsync(entry.Entry, cancellationToken);
            progress.AddItem(new ImportPreviewItem(
                entry.Provider.Provider,
                track.ExternalId,
                track.Url,
                entry.Order,
                track.Title,
                track.MainArtists,
                track.FeaturedArtists,
                track.AlbumTitle ?? entry.Entry.PlaylistTitle ?? track.Title,
                track.ReleaseDate,
                track.Duration is TimeSpan duration ? (int)duration.TotalSeconds : null,
                track.ThumbnailUrl,
                null));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the video {ExternalId} failed.", entry.Entry.ExternalId);
            progress.AddError(
                entry.Entry.Url,
                $"\"{entry.Entry.Title ?? entry.Entry.ExternalId}\" could not be read. It may be private, removed or age-restricted.");
        }
    }

    private async Task FinishAsync(
        PreviewProgress progress,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ImportPreviewItem> items = progress.Items();
        Dictionary<string, PreviousImport> previousImports = await FindPreviousImportsAsync(items, cancellationToken);
        progress.ReplaceItems([.. items.Select(i => i with
        {
            PreviousImport = previousImports.GetValueOrDefault($"{i.Provider}:{i.ExternalId}"),
        })]);

        ImportReferenceResolutions resolutions = await _resolver.ResolveAsync(
            items.SelectMany(i => i.MainArtists.Concat(i.FeaturedArtists)),
            items.Select(i => i.AlbumTitle),
            cancellationToken);

        await SaveAsync(progress, ImportPreviewDetails.Ready, resolutions, cancellationToken);
    }

    private async Task<Dictionary<string, PreviousImport>> FindPreviousImportsAsync(
        IReadOnlyList<ImportPreviewItem> items,
        CancellationToken cancellationToken)
    {
        Dictionary<string, PreviousImport> found = [];

        foreach (IGrouping<string, ImportPreviewItem> group in items.GroupBy(i => i.Provider))
        {
            IReadOnlyList<PreviousImport> previous = await _readService.FindPreviousImportsAsync(
                group.Key,
                [.. group.Select(i => i.ExternalId)],
                cancellationToken);

            foreach (PreviousImport import in previous)
            {
                found.TryAdd($"{group.Key}:{import.ExternalId}", import);
            }
        }

        return found;
    }

    private async Task SaveAsync(
        PreviewProgress progress,
        string status,
        ImportReferenceResolutions? resolutions,
        CancellationToken cancellationToken)
    {
        await _previewStore.SaveAsync(progress.ToDetails(status, resolutions), cancellationToken);
        await _notifications.SendImportPreviewUpdatedAsync(progress.UserId, progress.PreviewId, cancellationToken);
    }

    private sealed record ListedEntry(
        IMetadataProvider Provider,
        SourceListingEntry Entry,
        int Order);

    /// <summary>Rows and errors collected so far; written from parallel reads, so every access is locked.</summary>
    private sealed class PreviewProgress(Guid previewId, Guid userId)
    {
        private readonly Lock _gate = new();
        private readonly List<ImportPreviewItem> _items = [];
        private readonly List<ImportPreviewError> _errors = [];

        public Guid PreviewId { get; } = previewId;
        public Guid UserId { get; } = userId;

        public void AddItem(ImportPreviewItem item)
        {
            lock (_gate)
            {
                _items.Add(item);
            }
        }

        public void AddError(string url, string message)
        {
            lock (_gate)
            {
                _errors.Add(new ImportPreviewError(url, message));
            }
        }

        public IReadOnlyList<ImportPreviewItem> Items()
        {
            lock (_gate)
            {
                return [.. _items.OrderBy(i => i.Order)];
            }
        }

        public void ReplaceItems(IEnumerable<ImportPreviewItem> items)
        {
            lock (_gate)
            {
                _items.Clear();
                _items.AddRange(items);
            }
        }

        public ImportPreviewDetails ToDetails(string status, ImportReferenceResolutions? resolutions)
        {
            lock (_gate)
            {
                return new ImportPreviewDetails(
                    PreviewId,
                    UserId,
                    status,
                    [.. _items.OrderBy(i => i.Order)],
                    [.. _errors],
                    resolutions);
            }
        }
    }
}
