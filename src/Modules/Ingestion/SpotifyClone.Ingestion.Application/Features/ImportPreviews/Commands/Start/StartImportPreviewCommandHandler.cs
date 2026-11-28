using SpotifyClone.Ingestion.Application.Abstractions.Providers;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;
using SpotifyClone.Ingestion.Application.Jobs;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Commands.Start;

internal sealed class StartImportPreviewCommandHandler(
    IEnumerable<IMetadataProvider> providers,
    IImportPreviewStore previewStore,
    IBackgroundJobService jobService,
    ICurrentUser currentUser)
    : ICommandHandler<StartImportPreviewCommand, StartImportPreviewCommandResult>
{
    private readonly IReadOnlyList<IMetadataProvider> _providers = [.. providers];
    private readonly IImportPreviewStore _previewStore = previewStore;
    private readonly IBackgroundJobService _jobService = jobService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<StartImportPreviewCommandResult>> Handle(
        StartImportPreviewCommand request,
        CancellationToken cancellationToken)
    {
        string[] urls = [.. request.Urls
            .Select(u => u.Trim())
            .Where(u => u.Length > 0)
            .Distinct()];

        if (!Array.TrueForAll(urls, IsSupported))
        {
            return Result.Failure<StartImportPreviewCommandResult>(ImportPreviewErrors.UnsupportedUrl);
        }

        var previewId = Guid.NewGuid();
        Guid userId = _currentUser.Id;
        string role = ImportBatchAccess.PrimaryRole(_currentUser);

        await _previewStore.SaveAsync(
            new ImportPreviewDetails(previewId, userId, ImportPreviewDetails.Reading, [], [], null),
            cancellationToken);

        _jobService.Enqueue<ImportPreviewJob>(
            BackgroundJobQueues.Ingestion,
            job => job.ProcessAsync(previewId, urls, userId, role, CancellationToken.None));

        return new StartImportPreviewCommandResult(previewId);
    }

    private bool IsSupported(string url)
        => Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
            _providers.Any(p => p.CanHandle(uri));
}
