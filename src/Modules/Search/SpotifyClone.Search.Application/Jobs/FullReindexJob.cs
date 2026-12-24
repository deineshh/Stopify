using Microsoft.Extensions.Logging;
using SpotifyClone.Search.Application.Abstractions.Clients;
using SpotifyClone.Search.Application.Abstractions.Services;
using SpotifyClone.Search.Application.Models;
using SpotifyClone.Search.Application.Models.Documents;
using SpotifyClone.Search.Application.Models.Documents.Compacts;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Accounts;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.Kernel.Contracts.Playlists;

namespace SpotifyClone.Search.Application.Jobs;

/// <summary>
/// Builds the whole search index again from the modules' own data. Runs every night, so whatever
/// an event handler missed is put right. What can't be found any more is removed.
/// </summary>
public sealed class FullReindexJob(
    IAccountsModuleSearchClient accountsClient,
    ICatalogModuleSearchClient catalogClient,
    IPlaylistsModuleSearchClient playlistsClient,
    ISearchIndexer searchIndexer,
    ILogger<FullReindexJob> logger)
{
    private readonly IAccountsModuleSearchClient _accountsClient = accountsClient;
    private readonly ICatalogModuleSearchClient _catalogClient = catalogClient;
    private readonly IPlaylistsModuleSearchClient _playlistsClient = playlistsClient;
    private readonly ISearchIndexer _searchIndexer = searchIndexer;
    private readonly ILogger<FullReindexJob> _logger = logger;

    public async Task ProcessAsync(
        CancellationToken cancellationToken = default)
    {
        // Everything is loaded first: when a module doesn't answer, the index stays as it is.
        IReadOnlyList<UserSharedDto> users = Require(await _accountsClient.GetAllUsersAsync(cancellationToken));
        IReadOnlyList<GenreSharedDto> genres = Require(await _catalogClient.GetAllGenresAsync(cancellationToken));
        IReadOnlyList<MoodSharedDto> moods = Require(await _catalogClient.GetAllMoodsAsync(cancellationToken));
        IReadOnlyList<ArtistSharedDto> allArtists = Require(await _catalogClient.GetAllArtistsAsync(cancellationToken));
        IReadOnlyList<AlbumSharedDto> allAlbums = Require(await _catalogClient.GetAllAlbumsAsync(cancellationToken));
        IReadOnlyList<TrackSharedDto> allTracks = Require(await _catalogClient.GetAllTracksAsync(cancellationToken));
        IReadOnlyList<PlaylistSharedDto> playlists = Require(await _playlistsClient.GetAllPlaylistsAsync(cancellationToken));

        // Music with a banned artist is hidden, like when the artist is banned.
        var bannedArtistIds = allArtists.Where(a => a.IsBanned).Select(a => a.Id).ToHashSet();
        List<ArtistSharedDto> artists = [.. allArtists.Where(a => !a.IsBanned)];
        List<AlbumSharedDto> albums = [.. allAlbums
            .Where(a => a.IsPublished && a.ReleaseDateUtc is not null)
            .Where(a => !a.ArtistIds.Any(bannedArtistIds.Contains))];
        List<TrackSharedDto> tracks = [.. allTracks
            .Where(t => t.IsPublished && t.ReleaseDateUtc is not null)
            .Where(t => !t.MainArtistIds.Concat(t.FeaturedArtistIds).Any(bannedArtistIds.Contains))];

        var userNames = users.ToDictionary(u => u.Id, u => u.Name);
        var genreNames = genres.ToDictionary(g => g.Id, g => g.Name);
        var moodNames = moods.ToDictionary(m => m.Id, m => m.Name);
        var artistNames = artists.ToDictionary(a => a.Id, a => a.Name);
        var albumTitles = allAlbums.ToDictionary(a => a.Id, a => a.Title);

        await ReplaceAsync(
            SearchIndexNames.Users,
            users.Select(u => new UserSearchDocument(u.Id.ToString(), u.Name, u.AvatarImageId?.ToString())),
            cancellationToken);
        await ReplaceAsync(
            SearchIndexNames.Genres,
            genres.Select(g => new GenreSearchDocument(g.Id.ToString(), g.Name, g.CoverImageId?.ToString())),
            cancellationToken);
        await ReplaceAsync(
            SearchIndexNames.Moods,
            moods.Select(m => new MoodSearchDocument(m.Id.ToString(), m.Name, m.CoverImageId?.ToString())),
            cancellationToken);
        await ReplaceAsync(
            SearchIndexNames.Artists,
            artists.Select(a => new ArtistSearchDocument(a.Id.ToString(), a.Name, a.IsVerified, a.AvatarImageId?.ToString())),
            cancellationToken);
        await ReplaceAsync(
            SearchIndexNames.Albums,
            albums.Select(a => ToDocument(a, artistNames)),
            cancellationToken);
        await ReplaceAsync(
            SearchIndexNames.Tracks,
            tracks.Select(t => ToDocument(t, albumTitles, artistNames, genreNames, moodNames)),
            cancellationToken);
        await ReplaceAsync(
            SearchIndexNames.Playlists,
            playlists.Where(p => p.IsPublic).Select(p => ToDocument(p, userNames)),
            cancellationToken);
    }

    private static AlbumSearchDocument ToDocument(
        AlbumSharedDto album,
        Dictionary<Guid, string> artistNames)
        => new(
            album.Id.ToString(),
            album.Title,
            album.ReleaseDateUtc!.Value.Year,
            album.Type,
            album.CoverImageId?.ToString() ?? string.Empty,
            [.. album.ArtistIds
                .Where(artistNames.ContainsKey)
                .Select(id => new ArtistCompactDocument(id.ToString(), artistNames[id]))]);

    private static TrackSearchDocument ToDocument(
        TrackSharedDto track,
        Dictionary<Guid, string> albumTitles,
        Dictionary<Guid, string> artistNames,
        Dictionary<Guid, string> genreNames,
        Dictionary<Guid, string> moodNames)
        => new(
            track.Id.ToString(),
            track.Title,
            track.IsExplicit,
            track.ReleaseDateUtc!.Value.Year,
            track.CoverImageId?.ToString() ?? string.Empty,
            track.AlbumId is not null && albumTitles.TryGetValue(track.AlbumId.Value, out string? title)
                ? new AlbumCompactDocument(track.AlbumId.Value.ToString(), title)
                : null,
            [.. track.MainArtistIds.Concat(track.FeaturedArtistIds)
                .Where(artistNames.ContainsKey)
                .Select(id => new ArtistCompactDocument(id.ToString(), artistNames[id]))],
            [.. track.GenreIds
                .Where(genreNames.ContainsKey)
                .Select(id => new GenreCompactDocument(id.ToString(), genreNames[id]))],
            [.. track.MoodIds
                .Where(moodNames.ContainsKey)
                .Select(id => new MoodCompactDocument(id.ToString(), moodNames[id]))]);

    private static PlaylistSearchDocument ToDocument(
        PlaylistSharedDto playlist,
        Dictionary<Guid, string> userNames)
        => new(
            playlist.Id.ToString(),
            playlist.Name,
            new UserCompactDocument(
                playlist.OwnerId.ToString(),
                userNames.GetValueOrDefault(playlist.OwnerId, "Unknown User")),
            playlist.CustomCoverImageId?.ToString(),
            [.. playlist.GeneratedCoverImageIds.Select(id => id.ToString())]);

    private static IReadOnlyList<T> Require<T>(Result<IReadOnlyList<T>> result)
        => result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException(
                $"The search index can't be rebuilt without {typeof(T).Name}s: {string.Join(", ", result.Errors.Select(e => e.Code))}");

    private async Task ReplaceAsync<T>(
        string indexName,
        IEnumerable<T> documents,
        CancellationToken cancellationToken)
    {
        List<T> all = [.. documents];
        await _searchIndexer.ReplaceDocumentsAsync(indexName, all, cancellationToken);

        _logger.LogInformation("Rebuilt the {IndexName} search index. Documents: {Count}.", indexName, all.Count);
    }
}
