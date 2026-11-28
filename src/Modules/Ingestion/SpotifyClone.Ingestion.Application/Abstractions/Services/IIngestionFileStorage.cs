namespace SpotifyClone.Ingestion.Application.Abstractions.Services;

/// <summary>Local scratch space for downloads, one folder per import batch.</summary>
public interface IIngestionFileStorage
{
    string GetBatchDirectory(Guid batchId);

    void DeleteBatchDirectory(Guid batchId);

    IReadOnlyList<StoredBatchDirectory> ListBatchDirectories();
}

public sealed record StoredBatchDirectory(
    Guid BatchId,
    DateTimeOffset LastWriteTimeUtc);
