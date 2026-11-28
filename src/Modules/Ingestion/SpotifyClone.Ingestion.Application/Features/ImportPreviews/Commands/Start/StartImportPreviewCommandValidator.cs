using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Commands.Start;

public sealed class StartImportPreviewCommandValidator
    : AbstractValidator<StartImportPreviewCommand>
{
    public const int MaxUrls = 50;

    public StartImportPreviewCommandValidator()
    {
        RuleFor(x => x.Urls)
            .NotEmpty().WithMessage("Paste at least one link.")
            .Must(urls => urls.Count <= MaxUrls).WithMessage($"Paste at most {MaxUrls} links at once.");

        RuleForEach(x => x.Urls)
            .Must(BeHttpUrl).WithMessage("\"{PropertyValue}\" is not a valid link.");
    }

    private static bool BeHttpUrl(string url)
        => Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
