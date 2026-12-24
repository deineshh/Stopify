using SpotifyClone.Playlists.Application.Abstractions.Data;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Playlists;
using SpotifyClone.Shared.ModuleRequests.Playlists.Playlists;

namespace SpotifyClone.Playlists.Application.ModuleRequests.Playlists;

internal sealed class ListAllPlaylistsModuleRequestHandler(
    IPlaylistReadService playlistReadService)
    : IQueryHandler<ListAllPlaylistsModuleRequest, IReadOnlyList<PlaylistSharedDto>>
{
    private readonly IPlaylistReadService _playlistReadService = playlistReadService;

    public async Task<Result<IReadOnlyList<PlaylistSharedDto>>> Handle(
        ListAllPlaylistsModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<PlaylistSummary> playlists = await _playlistReadService.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<PlaylistSharedDto>>([.. playlists
            .Select(p => new PlaylistSharedDto(
                p.Id,
                p.Name,
                p.IsPublic,
                p.OwnerId,
                p.CustomCover?.ImageId,
                p.GeneratedCoverImageIds))]);
    }
}
