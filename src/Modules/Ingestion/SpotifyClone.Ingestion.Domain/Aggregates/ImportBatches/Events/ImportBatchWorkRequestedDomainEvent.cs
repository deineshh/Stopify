using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Events;

/// <summary>Raised when the import job has work to do: after Save, a retry or "Publish anyway".</summary>
public sealed record ImportBatchWorkRequestedDomainEvent(
    ImportBatchId Id)
    : DomainEvent;
