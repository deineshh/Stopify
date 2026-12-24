import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LibraryService } from './library.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { provideTestDefaults } from '../../testing/test-providers';
import { albumDto, artistDto } from '../../testing/catalog.fixtures';
import {
  flushLibrary,
  flushLibraryEntries,
  flushLikedSongsLookup,
  isCollaborativePlaylistsRequest,
  isFollowedArtistsRequest,
  isHistoryRequest,
  isLikedSongsRequest,
  isOwnPlaylistsRequest,
  isSavedAlbumsRequest,
} from '../../testing/library.fixtures';

const playlist = (id: string, name: string, extra: object = {}) => ({
  id,
  name,
  description: null,
  isPublic: false,
  ownerId: 'u1',
  customCover: null,
  generatedCoverImageIds: [],
  createdAtUtc: '2026-12-01T00:00:00Z',
  ...extra,
});

describe('LibraryService', () => {
  function setup(status: 'anonymous' | 'authenticated' = 'authenticated') {
    const auth = mockAuthStore(status);
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), auth.provider] });
    const service = TestBed.inject(LibraryService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    return { service, http, auth };
  }

  /** Lets the resources apply their responses (the Liked Songs lookup and the artists and albums come back empty). */
  async function settle() {
    flushLikedSongsLookup(TestBed.inject(HttpTestingController));
    flushLibraryEntries(TestBed.inject(HttpTestingController));
    await TestBed.inject(ApplicationRef).whenStable();
  }

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    localStorage.removeItem('stopify.librarySort');
  });

  it('loads nothing while signed out', () => {
    const { service, http } = setup('anonymous');
    http.expectNone(isOwnPlaylistsRequest);
    http.expectNone(isCollaborativePlaylistsRequest);
    http.expectNone(isFollowedArtistsRequest);
    http.expectNone(isSavedAlbumsRequest);
    expect(service.items()).toEqual([]);
    expect(service.isLoading()).toBe(false);
  });

  it("maps the user's playlists, then the ones they collaborate on", async () => {
    const { service, http } = setup();
    expect(service.isLoading()).toBe(true);
    const collaborative = http.expectOne(isCollaborativePlaylistsRequest);
    expect(collaborative.request.params.getAll('collaboratorIds')).toEqual(['u1']);
    collaborative.flush([playlist('p3', 'Band practice', { ownerId: 'u2' }), playlist('p1', 'Road trip')]);
    http.expectOne(isOwnPlaylistsRequest).flush([
      playlist('p1', 'Road trip', { generatedCoverImageIds: ['g1'] }),
      playlist('p2', 'Shared mix', { ownerId: 'someone-else' }),
    ]);
    await settle();

    expect(service.items()).toEqual([
      {
        id: 'p1',
        title: 'Road trip',
        kind: 'playlist',
        cover: '/images/g1/image.webp',
        addedAt: Date.UTC(2026, 11, 1),
        subtitle: 'Aqua Studios',
        link: ['/playlist', 'p1'],
        owned: true,
        collaborative: false,
        isPublic: false,
        description: null,
        hasCustomCover: false,
      },
      {
        id: 'p2',
        title: 'Shared mix',
        kind: 'playlist',
        cover: undefined,
        addedAt: Date.UTC(2026, 11, 1),
        subtitle: undefined,
        link: ['/playlist', 'p2'],
        owned: false,
        collaborative: false,
        isPublic: false,
        description: null,
        hasCustomCover: false,
      },
      {
        id: 'p3',
        title: 'Band practice',
        kind: 'playlist',
        cover: undefined,
        addedAt: Date.UTC(2026, 11, 1),
        subtitle: 'Collaborative',
        link: ['/playlist', 'p3'],
        owned: false,
        collaborative: true,
        isPublic: false,
        description: null,
        hasCustomCover: false,
      },
    ]);
    // "Add to playlist" offers your own playlists and the ones you collaborate on.
    expect(service.editablePlaylists().map((item) => item.id)).toEqual(['p1', 'p3']);
  });

  it('keeps your own playlists when the collaborative ones fail to load', async () => {
    const { service, http } = setup();
    http.expectOne(isCollaborativePlaylistsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    http.expectOne(isOwnPlaylistsRequest).flush([playlist('p1', 'Road trip')]);
    await settle();
    expect(service.items().map((item) => item.id)).toEqual(['p1']);
    expect(service.error()).toBeFalsy();
  });

  it('lists the followed artists and the saved albums after the playlists', async () => {
    const { service, http } = setup();
    flushLibraryEntries(http, [artistDto('desh', 'DESH')], [albumDto('a1', 'BAKPAKK')]);
    flushLibrary(http, [playlist('p1', 'Road trip')]);
    await settle();

    expect(service.items().map((item) => [item.kind, item.title])).toEqual([
      ['playlist', 'Road trip'],
      ['artist', 'DESH'],
      ['album', 'BAKPAKK'],
    ]);
    service.toggleFilter('albums');
    expect(service.visibleItems().map((item) => item.id)).toEqual(['a1']);
    expect(service.editablePlaylists().map((item) => item.id)).toEqual(['p1']);
  });

  it("lists saved playlists after the user's own, without repeating a collaborative one", async () => {
    const { service, http } = setup();
    flushLibraryEntries(http, [], [], [playlist('p3', 'Band practice', { ownerId: 'u2' }), playlist('p4', 'Focus', { ownerId: 'u3' })]);
    flushLibrary(http, [playlist('p1', 'Road trip')], [playlist('p3', 'Band practice', { ownerId: 'u2' })]);
    await settle();
    expect(service.items().map((item) => [item.id, !!item.saved])).toEqual([
      ['p1', false],
      ['p3', false],
      ['p4', true],
    ]);
    // Only its owner and collaborators add songs to it.
    expect(service.editablePlaylists().map((item) => item.id)).toEqual(['p1', 'p3']);
  });

  it('reloads the artists or albums only when they failed to load', async () => {
    const { service, http } = setup();
    http.expectOne(isSavedAlbumsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    flushLibrary(http, [playlist('p1', 'Road trip')]);
    await settle();
    expect(service.items().map((item) => item.id)).toEqual(['p1']);
    expect(service.error()).toBeTruthy();

    service.reload();
    TestBed.tick();
    http.expectNone(isFollowedArtistsRequest);
    flushLibraryEntries(http, [], [albumDto('a1', 'BAKPAKK')]);
    flushLibrary(http, [playlist('p1', 'Road trip')]);
    await settle();
    expect(service.items().map((item) => item.id)).toEqual(['p1', 'a1']);
    expect(service.error()).toBeFalsy();
  });

  it('filters by title and kind', async () => {
    const { service, http } = setup();
    flushLibrary(http, [playlist('p1', 'Road trip'), playlist('p2', 'Night drive')]);
    await settle();

    service.query.set('ROAD');
    expect(service.visibleItems().map((i) => i.id)).toEqual(['p1']);
    service.query.set('');

    service.toggleFilter('artists');
    expect(service.filter()).toBe('artists');
    expect(service.visibleItems()).toEqual([]);
    service.toggleFilter('artists');
    expect(service.filter()).toBeNull();
    expect(service.visibleItems().length).toBe(2);
  });

  it('starts with what was played or added last', async () => {
    const { service, http } = setup();
    http.expectOne(isHistoryRequest).flush([
      { contextType: 'playlist', playedAtUtc: '2026-12-24T12:00:00Z', album: null, playlist: playlist('p2', 'Old'), artist: null },
    ]);
    // Followed and saved on Dec 24 at 10:00.
    flushLibraryEntries(http, [artistDto('desh', 'DESH')]);
    flushLibrary(http, [playlist('p1', 'New', { createdAtUtc: '2026-12-24T11:00:00Z' }), playlist('p2', 'Old'), playlist('p3', 'Older')]);
    await settle();
    expect(service.visibleItems().map((item) => item.title)).toEqual(['Old', 'New', 'DESH', 'Older']);
  });

  it('sorts by title or creator, and remembers the order', async () => {
    const { service, http } = setup();
    flushLibraryEntries(
      http,
      [artistDto('desh', 'DESH')],
      [{ ...albumDto('a1', 'Bakpakk'), mainArtists: [artistDto('yf', 'Young Fly')] }],
    );
    flushLibrary(http, [playlist('p1', 'Road trip'), playlist('p2', 'evening')]);
    await settle();
    const titles = () => service.visibleItems().map((item) => item.title);
    expect(titles()).toEqual(['DESH', 'Bakpakk', 'Road trip', 'evening']);

    service.sort.set('alphabetical');
    expect(titles()).toEqual(['Bakpakk', 'DESH', 'evening', 'Road trip']);
    service.sort.set('creator');
    // By Aqua Studios (the user), DESH and Young Fly.
    expect(titles()).toEqual(['evening', 'Road trip', 'DESH', 'Bakpakk']);

    TestBed.tick();
    expect(localStorage.getItem('stopify.librarySort')).toBe('creator');
  });

  it('drops the library on sign-out', async () => {
    const { service, http, auth } = setup();
    flushLibrary(http, [playlist('p1', 'Road trip')]);
    await settle();
    expect(service.items().length).toBe(1);

    auth.mock.logout();
    TestBed.tick();
    expect(service.items()).toEqual([]);
  });

  it('exposes errors and reloads on request', async () => {
    const { service, http } = setup();
    http.expectOne(isCollaborativePlaylistsRequest).flush([]);
    http.expectOne(isOwnPlaylistsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    await settle();
    expect(service.error()).toBeTruthy();

    service.reload();
    TestBed.tick();
    flushLibrary(http, []);
    await settle();
    expect(service.error()).toBeFalsy();
  });

  it('pins Liked Songs first, with its own cover, and keeps it out of "Add to playlist"', async () => {
    // The full app setup: Liked Songs reads its revisions from the playlist editor.
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider] });
    const service = TestBed.inject(LibraryService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    http.expectOne(isLikedSongsRequest).flush([playlist('liked', 'Liked Songs')]);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    await new Promise((resolve) => setTimeout(resolve));
    http.expectOne('/api/v1/playlists/liked').flush({ ...playlist('liked', 'Liked Songs'), customCoverImageId: null, collaborators: [], tracks: [{ id: 't1', position: 0 }, { id: 't2', position: 1 }] });
    flushLibrary(http, [playlist('p1', 'Afternoon'), playlist('liked', 'Liked Songs')]);
    await settle();

    expect(service.items().map((item) => item.id)).toEqual(['liked', 'p1']);
    service.sort.set('alphabetical');
    expect(service.visibleItems().map((item) => item.id)).toEqual(['liked', 'p1']);
    expect(service.items()[0]).toMatchObject({ likedSongs: true, cover: '/assets/images/liked-songs.svg', subtitle: 'Aqua Studios' });
    expect(service.editablePlaylists().map((item) => item.id)).toEqual(['p1']);
  });
});
