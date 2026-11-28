namespace SpotifyClone.Ingestion.Infrastructure.Processes;

/// <summary>Runs a command-line tool without a shell: every argument is passed as is, nothing is interpreted.</summary>
internal interface IProcessRunner
{
    Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken = default);
}
