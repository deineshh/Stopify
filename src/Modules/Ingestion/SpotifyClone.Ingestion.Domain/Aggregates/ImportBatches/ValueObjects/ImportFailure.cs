using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

/// <summary>
/// Why a song failed: the stage it got to, one sentence for the user, and the errors behind it
/// (the codes and descriptions of the failed Results, or of the exception) for "See details".
/// </summary>
public sealed record ImportFailure : ValueObject
{
    public ImportFailureStage Stage { get; }
    public string Reason { get; }
    public IReadOnlyList<ImportFailureError> Errors { get; }

    public ImportFailure(
        ImportFailureStage stage,
        string reason,
        IEnumerable<ImportFailureError>? errors = null)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        Stage = stage;
        Reason = ImportBatchRules.TrimReason(reason.Trim());
        Errors = [.. (errors ?? []).Take(ImportBatchRules.MaxFailureErrors)];
    }
}

/// <summary>One error behind a failure, as the module that raised it described it.</summary>
public sealed record ImportFailureError : ValueObject
{
    public string Code { get; }
    public string Message { get; }

    public ImportFailureError(string code, string message)
    {
        Code = string.IsNullOrWhiteSpace(code) ? "Unknown" : code.Trim();
        Message = ImportBatchRules.TrimReason(string.IsNullOrWhiteSpace(message) ? "No details." : message.Trim());
    }
}
