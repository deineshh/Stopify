using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SpotifyClone.Search.Application.Abstractions.Clients;
using SpotifyClone.Search.Application.Abstractions.Services;
using SpotifyClone.Search.Application.Jobs;
using SpotifyClone.Search.Application.Models;
using SpotifyClone.Search.Application.Models.Documents;
using SpotifyClone.Search.Application.Models.Documents.Compacts;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Accounts;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.Kernel.Contracts.Playlists;

namespace SpotifyClone.Search.Application.Tests.Jobs;

public sealed class FullReindexJobTests
{
    private static readonly DateTimeOffset ReleaseDate = new(2025, 5, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly UserSharedDto _user = new(Guid.NewGuid(), "Someone", null);
    private readonly GenreSharedDto _genre = new(Guid.NewGuid(), "Rap", null);
    private readonly MoodSharedDto _mood = new(Guid.NewGuid(), "Party", null);
    private readonly ArtistSharedDto _artist = new(Guid.NewGuid(), "Artist", true, false, null);
    private readonly ArtistSharedDto _bannedArtist = new(Guid.NewGuid(), "Banned", false, true, null);

    private readonly Mock<IAccountsModuleSearchClient> _accountsClient = new();
    private readonly Mock<ICatalogModuleSearchClient> _catalogClient = new();
    private readonly Mock<IPlaylistsModuleSearchClient> _playlistsClient = new();
    private readonly FakeSearchIndexer _searchIndexer = new();

    private readonly FullReindexJob _job;

    public FullReindexJobTests()
    {
        _job = new FullReindexJob(
            _accountsClient.Object,
            _catalogClient.Object,
            _playlistsClient.Object,
            _searchIndexer,
            NullLogger<FullReindexJob>.Instance);

        _accountsClient.Setup(x => x.GetAllUsersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<UserSharedDto>>([_user]));
        _catalogClient.Setup(x => x.GetAllGenresAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<GenreSharedDto>>([_genre]));
        _catalogClient.Setup(x => x.GetAllMoodsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<MoodSharedDto>>([_mood]));
        _catalogClient.Setup(x => x.GetAllArtistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<ArtistSharedDto>>([_artist, _bannedArtist]));
        SetupAlbums();
        SetupTracks();
        SetupPlaylists();
    }

    [Fact]
    public async Task ProcessAsync_Should_NameAlbumAndArtistsOfEveryTrack()
    {
        // Arrange (more than Meilisearch returns in one search by default)
        AlbumSharedDto[] albums = [.. Enumerable.Range(1, 30).Select(i => CreateAlbum($"Album {i}"))];
        TrackSharedDto[] tracks = [.. albums.Select(a => CreateTrack($"Song on {a.Title}", a.Id))];
        SetupAlbums(albums);
        SetupTracks(tracks);

        // Act
        await _job.ProcessAsync();

        // Assert
        _searchIndexer.Documents<AlbumSearchDocument>(SearchIndexNames.Albums).Should().HaveCount(30);

        IReadOnlyCollection<TrackSearchDocument> documents = _searchIndexer.Documents<TrackSearchDocument>(SearchIndexNames.Tracks);
        documents.Should().HaveCount(30);
        documents.Should().OnlyContain(t => t.Album != null && t.Title == $"Song on {t.Album.Title}");
        documents.Should().OnlyContain(t => t.Artists.Single() == new ArtistCompactDocument(_artist.Id.ToString(), "Artist"));
        documents.Should().OnlyContain(t => t.Genres.Single().Name == "Rap" && t.Moods.Single().Name == "Party");
        documents.Should().OnlyContain(t => t.ReleaseYear == 2025);
    }

    [Fact]
    public async Task ProcessAsync_Should_IndexAlbumWithoutCover()
    {
        // Arrange
        AlbumSharedDto album = CreateAlbum("No cover") with { CoverImageId = null };
        SetupAlbums(album);

        // Act
        await _job.ProcessAsync();

        // Assert
        _searchIndexer.Documents<AlbumSearchDocument>(SearchIndexNames.Albums)
            .Should().ContainSingle(a => a.Title == "No cover" && a.CoverImageId.Length == 0);
    }

    [Fact]
    public async Task ProcessAsync_Should_LeaveOutWhatIsNotPublic()
    {
        // Arrange
        AlbumSharedDto album = CreateAlbum("Published");
        SetupAlbums(
            album,
            CreateAlbum("Draft") with { IsPublished = false },
            CreateAlbum("Banned") with { ArtistIds = [_bannedArtist.Id] });
        SetupTracks(
            CreateTrack("Published", album.Id),
            CreateTrack("Archived", album.Id) with { IsPublished = false },
            CreateTrack("Banned", album.Id) with { FeaturedArtistIds = [_bannedArtist.Id] });
        SetupPlaylists(
            new PlaylistSharedDto(Guid.NewGuid(), "Public", true, _user.Id, null, []),
            new PlaylistSharedDto(Guid.NewGuid(), "Private", false, _user.Id, null, []));

        // Act
        await _job.ProcessAsync();

        // Assert
        _searchIndexer.Documents<ArtistSearchDocument>(SearchIndexNames.Artists).Select(a => a.Name).Should().Equal("Artist");
        _searchIndexer.Documents<AlbumSearchDocument>(SearchIndexNames.Albums).Select(a => a.Title).Should().Equal("Published");
        _searchIndexer.Documents<TrackSearchDocument>(SearchIndexNames.Tracks).Select(t => t.Title).Should().Equal("Published");
        _searchIndexer.Documents<PlaylistSearchDocument>(SearchIndexNames.Playlists)
            .Should().ContainSingle(p => p.Name == "Public" && p.Owner.Name == "Someone");
    }

    [Fact]
    public async Task ProcessAsync_Should_EmptyIndex_When_NothingIsLeftForIt()
    {
        // Act
        await _job.ProcessAsync();

        // Assert
        _searchIndexer.Documents<TrackSearchDocument>(SearchIndexNames.Tracks).Should().BeEmpty();
        _searchIndexer.Documents<PlaylistSearchDocument>(SearchIndexNames.Playlists).Should().BeEmpty();
    }

    [Fact]
    public async Task ProcessAsync_Should_LeaveIndexAsItIs_When_ModuleDoesNotAnswer()
    {
        // Arrange
        _playlistsClient.Setup(x => x.GetAllPlaylistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<IReadOnlyList<PlaylistSharedDto>>(CommonErrors.Unknown));

        // Act
        Func<Task> act = () => _job.ProcessAsync();

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _searchIndexer.IsUntouched.Should().BeTrue();
    }

    private AlbumSharedDto CreateAlbum(string title)
        => new(Guid.NewGuid(), title, ReleaseDate, "single", true, Guid.NewGuid(), [_artist.Id]);

    private TrackSharedDto CreateTrack(string title, Guid albumId)
        => new(
            Guid.NewGuid(), title, false, ReleaseDate, true, Guid.NewGuid(), albumId,
            [_artist.Id], [], [_genre.Id], [_mood.Id]);

    private void SetupAlbums(params AlbumSharedDto[] albums)
        => _catalogClient.Setup(x => x.GetAllAlbumsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<AlbumSharedDto>>(albums));

    private void SetupTracks(params TrackSharedDto[] tracks)
        => _catalogClient.Setup(x => x.GetAllTracksAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<TrackSharedDto>>(tracks));

    private void SetupPlaylists(params PlaylistSharedDto[] playlists)
        => _playlistsClient.Setup(x => x.GetAllPlaylistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<PlaylistSharedDto>>(playlists));

    /// <summary>Keeps what the job put in each index.</summary>
    private sealed class FakeSearchIndexer : ISearchIndexer
    {
        private readonly Dictionary<string, object> _indexes = [];

        public bool IsUntouched => _indexes.Count == 0;

        public IReadOnlyCollection<T> Documents<T>(string indexName)
            => (IReadOnlyCollection<T>)_indexes[indexName];

        public Task ReplaceDocumentsAsync<T>(
            string indexName,
            IReadOnlyCollection<T> documents,
            CancellationToken cancellationToken = default)
        {
            _indexes[indexName] = documents;
            return Task.CompletedTask;
        }

        public Task IndexDocumentAsync<T>(string indexName, T document, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task IndexDocumentsAsync<T>(string indexName, IEnumerable<T> documents, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task DeleteDocumentAsync(string indexName, string documentId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteDocumentsAsync(string indexName, IEnumerable<string> documentIds, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
