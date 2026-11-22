using Hangfire;
using Hangfire.Storage;
using SpotifyClone.Ingestion.Application.Abstractions.Services;

namespace SpotifyClone.Ingestion.Infrastructure.Locks;

/// <summary>Uses Hangfire's own distributed lock (kept in Redis), so no extra infrastructure is needed.</summary>
internal sealed class HangfireImportBatchLock(
    JobStorage jobStorage)
    : IImportBatchLock
{
    private static readonly TimeSpan _waitTimeout = TimeSpan.FromSeconds(1);

    private readonly JobStorage _jobStorage = jobStorage;

    public IDisposable? TryAcquire(Guid batchId)
    {
        IStorageConnection connection = _jobStorage.GetConnection();
        try
        {
            IDisposable handle = connection.AcquireDistributedLock($"ingestion:batch:{batchId}", _waitTimeout);
            return new Releaser(handle, connection);
        }
        catch (DistributedLockTimeoutException)
        {
            connection.Dispose();
            return null;
        }
    }

    private sealed class Releaser(IDisposable handle, IStorageConnection connection) : IDisposable
    {
        public void Dispose()
        {
            handle.Dispose();
            connection.Dispose();
        }
    }
}
