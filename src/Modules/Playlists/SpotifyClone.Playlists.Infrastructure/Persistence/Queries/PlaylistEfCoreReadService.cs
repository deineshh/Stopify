using Microsoft.EntityFrameworkCore;
using SpotifyClone.Playlists.Application.Abstractions.Clients;
using SpotifyClone.Playlists.Application.Abstractions.Data;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries;
using SpotifyClone.Playlists.Application.Models;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.Entities;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.Enums;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.ValueObjects;
using SpotifyClone.Playlists.Infrastructure.Persistence.Database;
using SpotifyClone.Playlists.Infrastructure.Persistence.Entities;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Playlists.Infrastructure.Persistence.Queries;

internal sealed class PlaylistEfCoreReadService(
    PlaylistsAppDbContext context,
    ICatalogModulePlaylistsClient catalogClient)
    : IPlaylistReadService
{
    private readonly PlaylistsAppDbContext _context = context;
    private readonly ICatalogModulePlaylistsClient _catalogClient = catalogClient;

    public async Task<PlaylistDetails?> GetDetailsAsync(
        PlaylistId id,
        CancellationToken cancellationToken = default)
    {
        var header = await _context.Playlists
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.OwnerId,
                p.IsPublic,
                p.Cover,
                Tracks = p.Tracks
                    .OrderBy(t => t.Position)
                    .Select(t => new { Id = t.Id.Value, AddedById = t.CreatorId.Value, t.AddedAtUtc })
                    .ToList(),
                CollaboratorIds = p.Collaborators.Select(c => c.Value).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (header == null)
        {
            return null;
        }

        IReadOnlyList<Guid> generatedCoverIds = await GetGeneratedCoverImageIdsAsync(
            header.Tracks.Select(t => t.Id).ToList(), cancellationToken);

        Guid ownerGuid = header.OwnerId.Value;
        string? ownerName = await _context.UserReferences
            .AsNoTracking()
            .Where(u => u.Id == ownerGuid)
            .Select(u => u.Name)
            .SingleOrDefaultAsync(cancellationToken);

        List<CollaboratorSummary> collaborators = await _context.UserReferences
            .AsNoTracking()
            .Where(u => header.CollaboratorIds.Contains(u.Id))
            .Select(u => new CollaboratorSummary(u.Id, u.Name, u.AvatarImageId))
            .ToListAsync(cancellationToken);

        return new PlaylistDetails(
            header.Id.Value,
            header.Name,
            header.Description,
            header.OwnerId.Value,
            ownerName,
            header.IsPublic,
            header.Cover == null ? null : new ImageMetadataDetails(
                header.Cover.ImageId.Value,
                header.Cover.Metadata.Width,
                header.Cover.Metadata.Height,
                header.Cover.Metadata.FileType.Value,
                header.Cover.Metadata.SizeInBytes),
            generatedCoverIds,
            collaborators,
            header.Tracks.Select((t, index) => new PlaylistTrackSummary(t.Id, index, t.AddedById, t.AddedAtUtc)).ToList()
        );
    }

    public async Task<IReadOnlyList<Guid>> GetGeneratedCoverImageIdsAsync(
        IReadOnlyList<Guid> trackIdsInOrder,
        CancellationToken cancellationToken = default)
    {
        if (trackIdsInOrder.Count <= 0)
        {
            return [];
        }

        Dictionary<Guid, Guid> coverMap = await _context.TrackReferences
            .AsNoTracking()
            .Where(t => trackIdsInOrder.Contains(t.Id) && t.CoverImageId != null)
            .Select(t => new { t.Id, t.CoverImageId })
            .ToDictionaryAsync(x => x.Id, x => x.CoverImageId!.Value, cancellationToken);

        return [.. trackIdsInOrder
            .Where(coverMap.ContainsKey)
            .Select(id => coverMap[id])
            .Take(4)];
    }

    public async Task<PagedList<PlaylistSummary>> ListAsync(
        UserId? ownerId,
        bool isAdmin,
        PlaylistFilterParams filters,
        PaginationParams pagination,
        CancellationToken cancellationToken)
    {
        IQueryable<Playlist> query = _context.Playlists.AsNoTracking();
        
        if (!isAdmin)
        {
            // Guests see public playlists; signed-in users also their own and the ones they collaborate on.
            query = ownerId is null
                ? query.Where(p => p.IsPublic)
                : query.Where(p => p.IsPublic ||
                    p.OwnerId == ownerId ||
                    p.Collaborators.Any(c => c.Value == ownerId.Value));
        }

        if (filters.Name is not null)
        {
            query = query.Where(p => EF.Functions.ILike(p.Name, filters.Name));
        }
        if (filters.Description is not null)
        {
            query = query.Where(p =>
                p.Description != null &&
                EF.Functions.ILike(p.Description, filters.Description));
        }
        if (filters.OwnerId is not null)
        {
            var owner = UserId.From(filters.OwnerId.Value);
            query = query.Where(p => p.OwnerId == owner);
        }
        if (filters.Type is not null)
        {
            PlaylistType type = Enum.Parse<PlaylistType>(filters.Type);
            query = query.Where(p => p.Type == type);
        }
        if (filters.IsPublic is not null)
        {
            query = query.Where(p => p.IsPublic == filters.IsPublic);
        }
        if (filters.Ids is not null && filters.Ids.Any())
        {
            var requestedIds = filters.Ids
                .Select(id => PlaylistId.From(id))
                .ToList();
            query = query.Where(p => requestedIds.Contains(p.Id));
        }
        if (filters.CollaboratorIds is not null)
        {
            query = query.Where(p => p.Collaborators.Any(c => filters.CollaboratorIds.Any(id => id == c.Value)));
        }
        if (filters.TrackIds is not null)
        {
            query = query.Where(p => p.Tracks.Any(t => filters.TrackIds.Any(id => id == t.Id.Value)));
        }
        if (filters.GenreIds is not null && filters.GenreIds.Any() ||
            filters.MoodIds is not null && filters.MoodIds.Any())
        {
            IEnumerable<TrackSharedDto> tracks =
                await _catalogClient.GetAllTracksAsync(cancellationToken);

            var matchingTrackGuids = tracks
                .Where(tr =>
                    (filters.GenreIds == null || !filters.GenreIds.Any() ||
                        tr.GenreIds.Any(g => filters.GenreIds.Contains(g)))
                    &&
                    (filters.MoodIds == null || !filters.MoodIds.Any() ||
                        tr.MoodIds.Any(m => filters.MoodIds.Contains(m)))
                )
                .Select(tr => tr.Id)
                .Distinct()
                .ToList();

            if (matchingTrackGuids.Count == 0)
            {
                query = query.Where(p => false);
            }
            else
            {
                var matchingTrackIds = matchingTrackGuids
                    .Select(id => TrackId.From(id))
                    .ToList();

                List<PlaylistId> matchingPlaylistIds = await _context.PlaylistTracks
                    .AsNoTracking()
                    .Where(pt => matchingTrackIds.Contains(pt.Id))
                    .Select(pt => pt.PlaylistId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                query = matchingPlaylistIds.Count == 0
                    ? query.Where(p => false)
                    : query.Where(p => matchingPlaylistIds.Contains(p.Id));
            }
        }

        var playlistsProjection = query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.IsPublic,
                p.OwnerId,
                p.Cover,
                p.CreatedAtUtc
            });

        var pagedPlaylists = await playlistsProjection.ToPagedListAsync(pagination, cancellationToken);
        var playlistIds = pagedPlaylists.Items.Select(p => p.Id).ToList();

        var playlistTracks = await _context.PlaylistTracks
            .AsNoTracking()
            .Where(pt => playlistIds.Contains(pt.PlaylistId))
            .OrderBy(pt => pt.Position)
            .Select(pt => new { pt.PlaylistId, pt.Id, pt.Position })
            .ToListAsync(cancellationToken);

        var allTrackIds = playlistTracks.Select(pt => pt.Id.Value).Distinct().ToList();

        Dictionary<Guid, Guid> trackCovers = await _context.TrackReferences
            .AsNoTracking()
            .Where(tr => allTrackIds.Contains(tr.Id) && tr.CoverImageId != null)
            .Select(tr => new { tr.Id, tr.CoverImageId })
            .ToDictionaryAsync(x => x.Id, x => x.CoverImageId!.Value, cancellationToken);

        var trackLookup = playlistTracks
            .Where(pt => trackCovers.ContainsKey(pt.Id.Value))
            .GroupBy(pt => pt.PlaylistId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.Position)
                      .Select(x => trackCovers[x.Id.Value])
                      .Take(4)
                      .ToList()
            );

        var items = pagedPlaylists.Items.Select(p => new PlaylistSummary(
            p.Id.Value,
            p.Name,
            p.Description,
            p.IsPublic,
            p.OwnerId.Value,
            p.Cover == null ? null : new ImageMetadataDetails(
                p.Cover.ImageId.Value,
                p.Cover.Metadata.Width,
                p.Cover.Metadata.Height,
                p.Cover.Metadata.FileType.Value,
                p.Cover.Metadata.SizeInBytes),
            trackLookup.GetValueOrDefault(p.Id) ?? new List<Guid>(),
            p.CreatedAtUtc
        )).ToList();

        return new PagedList<PlaylistSummary>(
            items,
            pagedPlaylists.TotalCount,
            pagedPlaylists.Page,
            pagedPlaylists.PageSize
        );
    }

    public async Task<IEnumerable<PlaylistSummary>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var playlistsProjection = await _context.Playlists
            .AsNoTracking()
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.IsPublic,
                p.OwnerId,
                p.Cover,
                p.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        if (playlistsProjection.Count <= 0)
        {
            return Enumerable.Empty<PlaylistSummary>();
        }

        var playlistIds = playlistsProjection.Select(p => p.Id).ToList();

        var playlistTracks = await _context.PlaylistTracks
            .AsNoTracking()
            .Where(pt => playlistIds.Contains(pt.PlaylistId))
            .OrderBy(pt => pt.Position)
            .Select(pt => new { pt.PlaylistId, pt.Id, pt.Position })
            .ToListAsync(cancellationToken);

        var allTrackIds = playlistTracks.Select(pt => pt.Id.Value).Distinct().ToList();

        Dictionary<Guid, Guid> trackCovers = await _context.TrackReferences
            .AsNoTracking()
            .Where(tr => allTrackIds.Contains(tr.Id) && tr.CoverImageId != null)
            .Select(tr => new { tr.Id, tr.CoverImageId })
            .ToDictionaryAsync(x => x.Id, x => x.CoverImageId!.Value, cancellationToken);

        var trackLookup = playlistTracks
            .Where(pt => trackCovers.ContainsKey(pt.Id.Value))
            .GroupBy(pt => pt.PlaylistId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.Position)
                      .Select(x => trackCovers[x.Id.Value])
                      .Take(4)
                      .ToList()
            );

        return playlistsProjection.Select(p => new PlaylistSummary(
            p.Id.Value,
            p.Name,
            p.Description,
            p.IsPublic,
            p.OwnerId.Value,
            p.Cover == null ? null : new ImageMetadataDetails(
                p.Cover.ImageId.Value,
                p.Cover.Metadata.Width,
                p.Cover.Metadata.Height,
                p.Cover.Metadata.FileType.Value,
                p.Cover.Metadata.SizeInBytes),
            trackLookup.GetValueOrDefault(p.Id) ?? new List<Guid>(),
            p.CreatedAtUtc
        )).ToList();
    }

    public async Task<IEnumerable<PlaylistSummary>> GetAllByTracksAsync(
        IEnumerable<TrackId> trackIds,
        CancellationToken cancellationToken)
    {
        IQueryable<PlaylistId> targetPlaylistIdsQuery = _context.PlaylistTracks
            .AsNoTracking()
            .Where(pt => trackIds.Contains(pt.Id))
            .Select(pt => pt.PlaylistId)
            .Distinct();

        var playlistsInfo = await _context.Playlists
            .AsNoTracking()
            .Where(p => targetPlaylistIdsQuery.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.IsPublic,
                p.OwnerId,
                p.Cover,
                p.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        if (playlistsInfo.Count <= 0)
        {
            return Enumerable.Empty<PlaylistSummary>();
        }

        var playlistIds = playlistsInfo.Select(p => p.Id).ToList();

        var trackLookup = await _context.PlaylistTracks
            .AsNoTracking()
            .Where(pt => playlistIds.Contains(pt.PlaylistId))
            .OrderBy(pt => pt.Position)
            .Select(pt => new
            {
                pt.PlaylistId,
                pt.Position,
                TrackIdGuid = pt.Id.Value
            })
            .Join(_context.TrackReferences,
                pt => pt.TrackIdGuid,
                tr => tr.Id,
                (pt, tr) => new { pt.PlaylistId, tr.CoverImageId })
            .ToListAsync(cancellationToken);

        var groupedCovers = trackLookup
            .GroupBy(x => x.PlaylistId)
            .ToDictionary(
                g => g.Key,
                g => g
                    .Where(x => x.CoverImageId is not null)
                    .Select(x => x.CoverImageId!.Value)
                    .Take(4)
                    .ToList());

        return playlistsInfo.Select(p => new PlaylistSummary(
            p.Id.Value,
            p.Name,
            p.Description,
            p.IsPublic,
            p.OwnerId.Value,
            p.Cover == null ? null : new ImageMetadataDetails(
                p.Cover.ImageId.Value,
                p.Cover.Metadata.Width,
                p.Cover.Metadata.Height,
                p.Cover.Metadata.FileType.Value,
                p.Cover.Metadata.SizeInBytes),
            groupedCovers.GetValueOrDefault(p.Id) ?? new List<Guid>(),
            p.CreatedAtUtc
        )).ToList();
    }
}
