using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;

namespace SpotifyClone.Ingestion.Infrastructure.Previews;

/// <summary>Previews live in Redis for an hour: long enough to review and save the form.</summary>
internal sealed class DistributedCacheImportPreviewStore(
    IDistributedCache cache)
    : IImportPreviewStore
{
    private const string KeyPrefix = "ingestion:preview:";

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly DistributedCacheEntryOptions _entryOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1),
    };

    private readonly IDistributedCache _cache = cache;

    public async Task SaveAsync(
        ImportPreviewDetails preview,
        CancellationToken cancellationToken = default)
        => await _cache.SetStringAsync(
            KeyPrefix + preview.PreviewId,
            JsonSerializer.Serialize(preview, _jsonOptions),
            _entryOptions,
            cancellationToken);

    public async Task<ImportPreviewDetails?> GetAsync(
        Guid previewId,
        CancellationToken cancellationToken = default)
    {
        string? json = await _cache.GetStringAsync(KeyPrefix + previewId, cancellationToken);

        return json is null
            ? null
            : JsonSerializer.Deserialize<ImportPreviewDetails>(json, _jsonOptions);
    }
}
