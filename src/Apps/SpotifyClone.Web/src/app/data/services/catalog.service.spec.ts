import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { CatalogService } from './catalog.service';
import { trackDto } from '../../testing/catalog.fixtures';

const artistDto = (id: string) => ({ id, name: `Artist ${id}`, status: 'Verified', ownerId: null, avatar: null });
const albumDto = (id: string) => ({
  id,
  title: `Album ${id}`,
  releaseDateUtc: '2024-03-01T00:00:00Z',
  status: 'published',
  type: 'album',
  cover: null,
  mainArtists: [artistDto('a')],
});
const playlistDto = (id: string) => ({
  id,
  name: `Playlist ${id}`,
  description: null,
  isPublic: true,
  ownerId: 'u1',
  customCover: null,
  generatedCoverImageIds: [],
  createdAtUtc: '2026-12-01T00:00:00Z',
});
const emptySearch = { users: [], genres: [], moods: [], artists: [], albums: [], tracks: [], playlists: [] };

const isHistoryRequest = (req: { url: string }) => req.url === '/api/v1/me/playback/history';
const isPopularArtistsRequest = (req: { url: string }) => req.url === '/api/v1/artists/popular';

describe('CatalogService', () => {
  let service: CatalogService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(CatalogService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('composes the home shelves and drops the ones that are empty or failed', async () => {
    const result = firstValueFrom(service.getHomeShelves());
    http.expectOne((req) => req.url === '/api/v1/albums').flush([albumDto('x')]);
    http.expectOne(isPopularArtistsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    http.expectOne((req) => req.url === '/api/v1/artists').flush(null, { status: 500, statusText: 'Server Error' });
    const playlists = http.expectOne((req) => req.url === '/api/v1/playlists');
    expect(playlists.request.params.get('isPublic')).toBe('true');
    playlists.flush([]);

    const shelves = await result;
    expect(shelves.map((s) => s.id)).toEqual(['new-releases']);
    expect(shelves[0].items[0]).toMatchObject({ id: 'x', title: 'Album x', kind: 'album' });
    expect(shelves[0].category).toBe('music');
  });

  it('puts the artists people listen to first, and fills the shelf up with others', async () => {
    const result = firstValueFrom(service.getHomeShelves());
    http.expectOne((req) => req.url === '/api/v1/albums').flush([]);
    http.expectOne((req) => req.url === '/api/v1/playlists').flush([]);
    http.expectOne(isPopularArtistsRequest).flush([artistDto('c'), artistDto('a')]);
    http.expectOne((req) => req.url === '/api/v1/artists').flush([artistDto('a'), artistDto('b'), artistDto('c')]);

    const [artists] = await result;
    expect(artists.title).toBe('Popular artists');
    expect(artists.items.map((card) => card.id)).toEqual(['c', 'a', 'b']);
  });

  it('uses the newest albums as shortcuts for guests', async () => {
    const guest = firstValueFrom(service.getHomePicks(false));
    http.expectOne((req) => req.url === '/api/v1/albums').flush([albumDto('x')]);
    const picks = await guest;
    expect(picks.shortcuts[0]).toMatchObject({ id: 'x', link: ['/album', 'x'], target: { kind: 'album', id: 'x' } });
    expect(picks.recentlyPlayed).toEqual([]);
  });

  it('picks what the user played last, topped up with their other playlists', async () => {
    const member = firstValueFrom(service.getHomePicks(true));
    const history = http.expectOne(isHistoryRequest);
    expect(history.request.params.get('pageSize')).toBe('12');
    history.flush([
      { contextType: 'playlist', playedAtUtc: '2026-12-24T10:00:00Z', album: null, playlist: playlistDto('p1'), artist: null },
      { contextType: 'artist', playedAtUtc: '2026-12-23T11:00:00Z', album: null, playlist: null, artist: artistDto('desh') },
      {
        contextType: 'album',
        playedAtUtc: '2026-12-23T10:00:00Z',
        album: { ...albumDto('x'), type: 'single' },
        playlist: null,
        artist: null,
      },
    ]);
    http.expectOne((req) => req.url === '/api/v1/me/playlists').flush([playlistDto('p1'), playlistDto('p2')]);

    const { shortcuts, recentlyPlayed } = await member;
    expect(recentlyPlayed.map((card) => [card.id, card.kind])).toEqual([
      ['p1', 'playlist'],
      ['desh', 'artist'],
      ['x', 'single'],
    ]);
    expect(shortcuts.map((shortcut) => shortcut.link)).toEqual([
      ['/playlist', 'p1'],
      ['/artist', 'desh'],
      ['/album', 'x'],
      ['/playlist', 'p2'],
    ]);
    expect(shortcuts[1].target).toEqual({ kind: 'artist', id: 'desh' });
  });

  it('fills the grid with at most eight shortcuts', async () => {
    const member = firstValueFrom(service.getHomePicks(true));
    const played = Array.from({ length: 12 }, (_, index) => albumDto(`a${index}`));
    http
      .expectOne(isHistoryRequest)
      .flush(
        played.map((album) => ({ contextType: 'album', playedAtUtc: '2026-12-24T10:00:00Z', album, playlist: null, artist: null })),
      );
    http.expectOne((req) => req.url === '/api/v1/me/playlists').flush([playlistDto('p')]);
    const { shortcuts, recentlyPlayed } = await member;
    expect(recentlyPlayed.length).toBe(12);
    expect(shortcuts.length).toBe(8);
  });

  it('leaves out the picks that fail to load', async () => {
    const result = firstValueFrom(service.getHomePicks(true));
    http.expectOne(isHistoryRequest).flush(null, { status: 500, statusText: 'Server Error' });
    http.expectOne((req) => req.url === '/api/v1/me/playlists').flush([playlistDto('p')]);
    const { shortcuts, recentlyPlayed } = await result;
    expect(shortcuts.map((shortcut) => shortcut.id)).toEqual(['p']);
    expect(recentlyPlayed).toEqual([]);
  });

  it('lists genres before moods, without a placeholder image when there is no cover', async () => {
    const result = firstValueFrom(service.getGenres());
    http.expectOne((req) => req.url === '/api/v1/genres').flush([{ id: 'g', name: 'Rock', coverImageId: 'img' }]);
    http.expectOne((req) => req.url === '/api/v1/moods').flush([{ id: 'm', name: 'Chill', coverImageId: null }]);

    const tiles = await result;
    expect(tiles.map((t) => [t.kind, t.name])).toEqual([['genre', 'Rock'], ['mood', 'Chill']]);
    expect(tiles[0].image).toBe('/images/img/image.webp');
    expect(tiles[1].image).toBe('');
  });

  it('puts a mood’s page together, with the artists of its most played songs first', async () => {
    const result = firstValueFrom(service.getGenre('mood', 'm'));
    const track = (id: string, artist: string) => ({ ...trackDto(id, 'al'), albumId: null, mainArtists: [artistDto(artist)] });
    http.expectOne('/api/v1/moods/m').flush({ id: 'm', name: 'Energetic', cover: null });
    http.expectOne((req) => req.url === '/api/v1/moods/m/top-tracks').flush([track('1', 'b'), track('2', 'c'), track('3', 'b')]);
    const artists = http.expectOne((req) => req.url === '/api/v1/artists');
    expect(artists.request.params.getAll('moodIds')).toEqual(['m']);
    artists.flush([artistDto('a'), artistDto('b')]);
    const albums = http.expectOne((req) => req.url === '/api/v1/albums');
    expect(albums.request.params.getAll('moodIds')).toEqual(['m']);
    albums.flush(null, { status: 500, statusText: 'Server Error' });

    const page = await result;
    expect(page).toMatchObject({ kind: 'mood', id: 'm', name: 'Energetic', image: '' });
    expect(page.popularTracks.map((t) => t.id)).toEqual(['1', '2', '3']);
    expect(page.shelves.map((s) => [s.id, s.items.map((card) => card.id)])).toEqual([['artists', ['b', 'c', 'a']]]);
  });

  it('picks an artist as the top result over albums and songs', async () => {
    const result = firstValueFrom(service.search('desh'));
    const req = http.expectOne((r) => r.url === '/api/v1/search');
    expect(req.request.params.get('searchTerm')).toBe('desh');
    req.flush({
      ...emptySearch,
      artists: [{ id: 'desh', name: 'DESH', isVerified: true, avatarImageId: null }],
      albums: [{ id: 'al', title: 'BAKPAKK', releaseYear: 2024, type: 'extended_play', coverImageId: null, artists: [] }],
    });

    const results = await result;
    expect(results.topResult).toMatchObject({ name: 'DESH', type: 'Artist', shape: 'circle', link: ['/artist', 'desh'] });
    expect(results.albums.length).toBe(1);
  });

  it('falls back to a song as the top result, which plays the songs that were found', async () => {
    const result = firstValueFrom(service.search('pan'));
    const track = (id: string) => ({
      id,
      title: `Song ${id}`,
      isExplicit: false,
      releaseYear: 2024,
      coverImageId: null,
      album: { id: 'al', title: 'BAKPAKK' },
      artists: [{ id: 'desh', name: 'DESH' }],
      genres: [],
      moods: [],
    });
    http.expectOne((r) => r.url === '/api/v1/search').flush({ ...emptySearch, tracks: ['1', '2', '3'].map(track) });

    const results = await result;
    expect(results.topResult).toMatchObject({
      type: 'Song',
      shape: 'rounded',
      link: ['/album', 'al'],
      target: { kind: 'search', query: 'pan', trackIds: ['1', '2', '3'], trackId: '1' },
    });
    expect(results.songs.length).toBe(3);
  });

  it('has no top result when nothing matched', async () => {
    const result = firstValueFrom(service.search('zzz'));
    http.expectOne((r) => r.url === '/api/v1/search').flush(emptySearch);
    expect((await result).topResult).toBeNull();
  });
});
