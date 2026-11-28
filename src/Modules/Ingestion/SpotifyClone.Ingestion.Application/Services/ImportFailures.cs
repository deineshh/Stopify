using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Services;

/// <summary>
/// Builds a song's <see cref="ImportFailure"/>: a sentence for the user plus the errors behind it,
/// taken from the failed <see cref="Result"/> of the module that refused, so "See details" shows exactly that.
/// </summary>
internal static class ImportFailures
{
    public static ImportFailure From(ImportFailureStage stage, string reason, Result result)
        => new(stage, reason, result.Errors.Select(ToFailureError));

    public static ImportFailure From(ImportFailureStage stage, string reason, Exception exception)
        => new(stage, reason, [new ImportFailureError(exception.GetType().Name, exception.Message)]);

    public static ImportFailure From(ImportFailureStage stage, string reason, params Error[] errors)
        => new(stage, reason, errors.Select(ToFailureError));

    private static ImportFailureError ToFailureError(Error error)
        => new(error.Code, error.Description);
}
