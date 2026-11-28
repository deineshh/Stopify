using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Converters;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations.Converters;

internal static class IngestionEfCoreValueConverters
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public static readonly StronglyTypedIdEfCoreConverter<ImportBatchId, Guid> ImportBatchIdConverter = new(
        v => ImportBatchId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<ImportItemId, Guid> ImportItemIdConverter = new(
        v => ImportItemId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<ResolutionKey, string> ResolutionKeyConverter = new(
        v => ResolutionKey.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<UserId, Guid> UserIdConverter = new(
        v => UserId.From(v));

    public static readonly ValueConverter<ImportBatchStatus, string> ImportBatchStatusConverter = new(
        s => s.Value,
        v => ImportBatchStatus.From(v));

    public static readonly ValueConverter<ImportItemStatus, string> ImportItemStatusConverter = new(
        s => s.Value,
        v => ImportItemStatus.From(v));

    public static readonly ValueConverter<ImportFailureStage?, string?> ImportFailureStageNullableConverter = new(
        s => s == null ? null : s.Value,
        v => v == null ? null : ImportFailureStage.From(v));

    /// <summary>A failed song's errors as a JSON array of { code, message } in a jsonb column.</summary>
    public static readonly ValueConverter<ImportFailureError[], string> ImportFailureErrorsConverter = new(
        v => SerializeFailureErrors(v),
        v => DeserializeFailureErrors(v));

    public static readonly ValueComparer<ImportFailureError[]> ImportFailureErrorsComparer = new(
        (a, b) => a!.SequenceEqual(b!),
        v => v.Aggregate(0, (hash, error) => HashCode.Combine(hash, error.GetHashCode())),
        v => v.ToArray());

    public static readonly ValueConverter<AlbumImportStatus, string> AlbumImportStatusConverter = new(
        s => s.Value,
        v => AlbumImportStatus.From(v));

    private static string SerializeFailureErrors(ImportFailureError[] errors)
        => JsonSerializer.Serialize(errors.Select(e => new StoredFailureError(e.Code, e.Message)), _json);

    private static ImportFailureError[] DeserializeFailureErrors(string json)
        => [.. (JsonSerializer.Deserialize<StoredFailureError[]>(json, _json) ?? []).Select(e => new ImportFailureError(e.Code, e.Message))];

    private sealed record StoredFailureError(string Code, string Message);
}
