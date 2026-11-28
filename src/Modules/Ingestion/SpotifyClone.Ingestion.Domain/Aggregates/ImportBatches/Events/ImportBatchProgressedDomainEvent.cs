using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Events;

/// <summary>Raised at most once per commit when anything about the batch changed, to refresh open progress views.</summary>
public sealed record ImportBatchProgressedDomainEvent(
    ImportBatchId Id,
    UserId RequestedBy)
    : DomainEvent;
