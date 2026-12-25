import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Track } from '../../models/catalog.models';
import { DownloadedCollection } from '../../models/download.models';
import { AlbumView } from '../../models/collection.models';
import { CollectionService } from '../collection.service';
import { CollectionTracks } from '../collection-tracks.service';
import { LibraryService } from '../library.service';
import { LikedSongs } from '../liked-songs.service';
import { SavedAlbums } from '../saved-albums.service';
import { DownloadStore } from './download-store';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { TEST_USER } from '../../../testing/auth.fixtures';
import { albumDto } from '../../../testing/catalog.fixtures';
import { fakeConnection } from '../../../testing/connection.fake';
import { fakeDownloads } from '../../../testing/downloads.fakes';
import { provideTestDefaults } from '../../../testing/test-providers';

const song = (id: string): Track => ({
  id,
  title: `Song ${id}`,
  artists: [],
  album: { id: 'a1', name: 'BAKPAKK' },
  cover: '',
  durationSeconds: 180,
});
const album: DownloadedCollection = {
  kind: 'album',
  id: 'a1',
  addedAt: 1,
  view: {
    id: 'a1',
    title: 'BAKPAKK',
    typeLabel: 'EP',
    cover: '/images/a1/image.webp',
    artists: [{ id: 'desh', name: 'DESH' }],
    releaseDate: null,
    tracks: [song('t1'), song('t2')],
    totalDurationSeconds: 360,
    moreBy: null,
  },
};
const likedSongs: DownloadedCollection = {
  kind: 'playlist',
  id: 'liked',
  addedAt: 2,
  likedSongs: true,
  view: {
    id: 'liked',
    title: 'Liked Songs',
    description: null,
    cover: '/images/a1/image.webp',
    hasCustomCover: false,
    isPublic: false,
    ownerId: TEST_USER.id,
    ownerName: 'Aqua Studios',
    tracks: [song('t1')],
    trackIds: ['t1'],
    collaborators: [],
    totalDurationSeconds: 180,
  },
};

describe('Downloads without a connection', () => {
  async function setup() {
    const { storage, providers } = fakeDownloads();
    storage.owner = { userId: TEST_USER.id, validUntil: Date.now() + 86_400_000 };
    await storage.saveCollection(album);
    await storage.saveCollection(likedSongs);
    await storage.saveTrack({ id: 't1', source: '/audio/t1/media_1.m3u8', files: [], bytes: 1 });
    const { online, provider } = fakeConnection(false);
    TestBed.configureTestingModule({
      providers: [...provideTestDefaults(), ...providers, mockAuthStore('authenticated').provider, provider],
    });
    const open = () => TestBed.inject(DownloadStore).open(TEST_USER.id);
    return { online, open, http: TestBed.inject(HttpTestingController) };
  }

  it('are what the library has', async () => {
    const { open } = await setup();
    const library = TestBed.inject(LibraryService);
    await open();
    TestBed.tick();
    expect(library.isLoading()).toBe(false);
    expect(library.items()).toEqual([
      expect.objectContaining({ id: 'liked', likedSongs: true, owned: true, cover: '/assets/images/liked-songs.svg' }),
      expect.objectContaining({ id: 'a1', kind: 'album', albumType: 'EP', subtitle: 'DESH', link: ['/album', 'a1'] }),
    ]);
    expect(TestBed.inject(SavedAlbums).has('a1')).toBe(true);
    expect(TestBed.inject(SavedAlbums).has('a2')).toBe(false);

    const liked = TestBed.inject(LikedSongs);
    expect(liked.isLikedSongs('liked')).toBe(true);
    expect(liked.isLiked('t1')).toBe(true);
    expect(liked.isLiked('t2')).toBe(false);
  });

  it('open as they were, and get up to date once there is a connection', async () => {
    const { online, open, http } = await setup();
    const shown: AlbumView[] = [];
    TestBed.inject(CollectionService)
      .getAlbum('a1')
      .subscribe((view) => shown.push(view));
    // The page can be there before the downloads are.
    expect(shown).toEqual([]);
    await open();
    expect(shown.map((view) => view.title)).toEqual(['BAKPAKK']);
    http.expectNone('/api/v1/albums/a1');

    online.set(true);
    TestBed.tick();
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1', 'BAKPAKK (Deluxe)'));
    for (const req of http.match((r) => r.url === '/api/v1/albums')) req.flush([]);
    expect(shown.map((view) => view.title)).toEqual(['BAKPAKK', 'BAKPAKK (Deluxe)']);
  });

  it('play only the songs that are here', async () => {
    const { open } = await setup();
    await open();
    let ids: string[] = [];
    TestBed.inject(CollectionTracks)
      .ids({ kind: 'album', id: 'a1' })
      .subscribe((songs) => (ids = songs));
    expect(ids).toEqual(['t1']);
  });
});
