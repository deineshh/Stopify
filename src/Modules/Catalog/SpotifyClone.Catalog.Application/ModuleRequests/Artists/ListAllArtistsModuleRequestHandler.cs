using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Enums;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Artists;

internal sealed class ListAllArtistsModuleRequestHandler(
    IArtistReadService artistReadService)
    : IQueryHandler<ListAllArtistsModuleRequest, IReadOnlyList<ArtistSharedDto>>
{
    private readonly IArtistReadService _artistReadService = artistReadService;

    public async Task<Result<IReadOnlyList<ArtistSharedDto>>> Handle(
        ListAllArtistsModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<ArtistSummary> artists = await _artistReadService.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ArtistSharedDto>>([.. artists
            .Select(a => new ArtistSharedDto(
                a.Id,
                a.Name,
                a.Status == ArtistStatus.Verified.Value,
                a.Status == ArtistStatus.Banned.Value,
                a.Avatar?.ImageId))]);
    }
}
