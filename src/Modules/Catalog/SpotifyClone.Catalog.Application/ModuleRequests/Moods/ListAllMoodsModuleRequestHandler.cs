using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Moods.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Moods;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Moods;

internal sealed class ListAllMoodsModuleRequestHandler(
    IMoodReadService moodReadService)
    : IQueryHandler<ListAllMoodsModuleRequest, IReadOnlyList<MoodSharedDto>>
{
    private readonly IMoodReadService _moodReadService = moodReadService;

    public async Task<Result<IReadOnlyList<MoodSharedDto>>> Handle(
        ListAllMoodsModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<MoodSummary> moods = await _moodReadService.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<MoodSharedDto>>([.. moods
            .Select(m => new MoodSharedDto(m.Id, m.Name, m.CoverImageId))]);
    }
}
