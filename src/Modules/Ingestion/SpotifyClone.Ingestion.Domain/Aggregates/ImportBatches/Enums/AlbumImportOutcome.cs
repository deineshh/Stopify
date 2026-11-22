namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;

/// <summary>What should happen to an album now, judged from the state of its songs.</summary>
public enum AlbumImportOutcome
{
    Waiting = 0,
    Publish = 1,
    LeaveUnpublished = 2,
    Skip = 3,
}
