namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

/// <summary>An earlier import of the same source video that finished, for the duplicate warning.</summary>
public sealed record PreviousImport(
    string ExternalId,
    Guid BatchId,
    Guid? TrackId,
    DateTimeOffset ImportedAtUtc);
