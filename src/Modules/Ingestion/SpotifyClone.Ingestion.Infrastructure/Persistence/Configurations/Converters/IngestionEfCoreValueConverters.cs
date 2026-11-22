using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Converters;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations.Converters;

internal static class IngestionEfCoreValueConverters
{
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

    public static readonly ValueConverter<AlbumImportStatus, string> AlbumImportStatusConverter = new(
        s => s.Value,
        v => AlbumImportStatus.From(v));
}
