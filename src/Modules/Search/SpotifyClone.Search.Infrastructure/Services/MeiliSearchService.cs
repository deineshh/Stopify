using Meilisearch;
using Microsoft.Extensions.Options;
using SpotifyClone.Search.Application.Abstractions.Services;

namespace SpotifyClone.Search.Infrastructure.Services;

/// <summary>
/// Meilisearch changes an index in the background. Every change here waits until it's done, so
/// what comes next (a published album, then its tracks) finds what was just added.
/// </summary>
public class MeiliSearchService(
    IOptions<MeiliSearchOptions> options)
    : ISearchIndexer, ISearchProvider
{
    /// <summary>As many as Meilisearch returns at most. On its own it would stop at 20.</summary>
    private const int MaxResults = 1000;

    private const double TaskTimeoutMs = 60_000;

    private readonly MeilisearchClient _client = new(
        options.Value.Endpoint, options.Value.MasterKey);

    public async Task IndexDocumentAsync<T>(
        string indexName,
        T document,
        CancellationToken cancellationToken = default)
        => await IndexDocumentsAsync(indexName, [document], cancellationToken);

    public async Task IndexDocumentsAsync<T>(
        string indexName,
        IEnumerable<T> documents,
        CancellationToken cancellationToken)
    {
        List<T> all = [.. documents];
        if (all.Count == 0)
        {
            return;
        }

        TaskInfo task = await _client.Index(indexName)
            .AddDocumentsAsync(all, cancellationToken: cancellationToken);
        await WaitForAsync(task, cancellationToken);
    }

    public async Task ReplaceDocumentsAsync<T>(
        string indexName,
        IReadOnlyCollection<T> documents,
        CancellationToken cancellationToken = default)
    {
        Meilisearch.Index index = _client.Index(indexName);

        TaskInfo task = await index.DeleteAllDocumentsAsync(cancellationToken);
        if (documents.Count > 0)
        {
            // Queued right behind the other one, so the index is only empty for a moment.
            task = await index.AddDocumentsAsync(documents, cancellationToken: cancellationToken);
        }

        await WaitForAsync(task, cancellationToken);
    }

    public async Task<Application.Models.SearchResult<T>> SearchAsync<T>(
        string indexName,
        string? filter = null,
        string? query = null,
        int? limit = null,
        CancellationToken cancellationToken = default)
    {
        Meilisearch.Index index = _client.Index(indexName);

        var searchParams = new SearchQuery
        {
            Limit = limit ?? MaxResults,
            Filter = filter,
        };
        ISearchable<T> searchResponse = await index.SearchAsync<T>(
            query,
            searchParams,
            cancellationToken);

        return new Application.Models.SearchResult<T>(
            searchResponse.Hits,
            searchResponse.Hits.Count);
    }

    public async Task DeleteDocumentAsync(
        string indexName,
        string documentId,
        CancellationToken cancellationToken = default)
    {
        TaskInfo task = await _client.Index(indexName)
            .DeleteOneDocumentAsync(documentId, cancellationToken);
        await WaitForAsync(task, cancellationToken);
    }

    public async Task DeleteDocumentsAsync(
        string indexName,
        IEnumerable<string> documentIds,
        CancellationToken cancellationToken = default)
    {
        TaskInfo task = await _client.Index(indexName)
            .DeleteDocumentsAsync(documentIds, cancellationToken);
        await WaitForAsync(task, cancellationToken);
    }

    private async Task WaitForAsync(TaskInfo task, CancellationToken cancellationToken)
    {
        TaskResource result = await _client.WaitForTaskAsync(
            task.TaskUid, TaskTimeoutMs, cancellationToken: cancellationToken);
        if (result.Status == TaskInfoStatus.Failed)
        {
            string? error = result.Error?.GetValueOrDefault("message");
            throw new InvalidOperationException(
                $"Meilisearch couldn't change the {task.IndexUid} index: {error}");
        }
    }
}
