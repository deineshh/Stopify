using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;

/// <summary>
/// Limits of one import. Title and name lengths mirror Catalog's rules (TrackTitleRules,
/// AlbumTitleRules, ArtistNameRules) so an import never fails on a length Catalog would refuse.
/// </summary>
public static class ImportBatchRules
{
    public const int MaxItems = 100;
    public const short TrackTitleMaxLength = 128;
    public const short AlbumTitleMaxLength = 25;
    public const short ArtistNameMaxLength = 30;
    public const short FailureReasonMaxLength = 500;
    public const int MaxFailureErrors = 10;

    public static void ValidateText(string value, short maxLength, string what)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidImportBatchDomainException($"{what} is required.");
        }

        if (value.Length > maxLength)
        {
            throw new InvalidImportBatchDomainException(
                $"{what} exceeds the maximum length of {maxLength} characters.");
        }
    }

    public static string TrimReason(string reason)
        => reason.Length <= FailureReasonMaxLength
            ? reason
            : reason[..FailureReasonMaxLength];
}
