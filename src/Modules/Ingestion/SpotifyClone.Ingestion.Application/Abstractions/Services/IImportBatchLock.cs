namespace SpotifyClone.Ingestion.Application.Abstractions.Services;

/// <summary>Makes sure only one job run works on a batch at a time, across all workers.</summary>
public interface IImportBatchLock
{
    /// <summary>Returns a handle to dispose when done, or null when another run holds the batch.</summary>
    IDisposable? TryAcquire(Guid batchId);
}
