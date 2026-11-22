using Microsoft.Extensions.Options;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Infrastructure.Configuration;

namespace SpotifyClone.Ingestion.Infrastructure.Storage;

internal sealed class LocalIngestionFileStorage(
    IOptions<IngestionOptions> options)
    : IIngestionFileStorage
{
    private readonly string _rootPath = options.Value.TempPath;

    public string GetBatchDirectory(Guid batchId)
    {
        string directory = Path.Combine(_rootPath, batchId.ToString());
        Directory.CreateDirectory(directory);

        return directory;
    }

    public void DeleteBatchDirectory(Guid batchId)
    {
        string directory = Path.Combine(_rootPath, batchId.ToString());
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    public IReadOnlyList<StoredBatchDirectory> ListBatchDirectories()
    {
        if (!Directory.Exists(_rootPath))
        {
            return [];
        }

        return [.. new DirectoryInfo(_rootPath)
            .EnumerateDirectories()
            .Where(d => Guid.TryParse(d.Name, out _))
            .Select(d => new StoredBatchDirectory(Guid.Parse(d.Name), d.LastWriteTimeUtc))];
    }
}
