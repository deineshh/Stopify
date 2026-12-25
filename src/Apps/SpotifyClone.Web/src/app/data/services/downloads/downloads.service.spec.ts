import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { ToastService } from '@core/notifications/toast.service';
import { PlaylistEditor } from '../playlist-editor.service';
import { SavedAlbums } from '../saved-albums.service';
import { DownloadStore } from './download-store';
import { Downloads } from './downloads.service';
import { SongUnavailableError, TrackDownloader } from './track-downloader';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { albumDto, artistDto, trackDto } from '../../../testing/catalog.fixtures';
import { fakeConnection } from '../../../testing/connection.fake';
import { fakeDownloads } from '../../../testing/downloads.fakes';
import { flushAnyLibrary } from '../../../testing/library.fixtures';
import { plainLyricsDto } from '../../../testing/lyrics.fixtures';
import { provideTestDefaults } from '../../../testing/test-providers';

describe('Downloads', () => {
  const album = { kind: 'album', id: 'a1' } as const;
  const inAMonth = new Date(Date.now() + 30 * 86_400_000).toISOString();

  /** `songs`: what the album `a1` has; `download`: what happens to a song. */
  async function setup({ premium = true, songs = ['t1', 't2'], online = true } = {}) {
    Object.defineProperty(navigator, 'locks', { configurable: true, value: { request: (_name: string, run: () => unknown) => run() } });
    const fakes = fakeDownloads();
    const auth = mockAuthStore('authenticated');
    auth.mock.isPremium.set(premium);
    const { online: connected, provider: connection } = fakeConnection(online);
    const download = vi.fn(async (source: string, _onProgress: (share: number) => void, _signal: AbortSignal) => ({
      source,
      files: [source],
      bytes: 100,
    }));
    TestBed.configureTestingModule({
      providers: [
        ...provideTestDefaults(),
        ...fakes.providers,
        auth.provider,
        connection,
        { provide: TrackDownloader, useValue: { download } },
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const downloads = TestBed.inject(Downloads);
    const album$ = { songs };
    /** Songs that have lyrics. */
    const sung = new Set<string>();
    let asked: string[][] = [];
    let refuse = false;

    /** Answers everything until nothing is asked any more. */
    const settle = async () => {
      for (let quiet = 0; quiet < 3; quiet++) {
        TestBed.tick();
        await new Promise((resolve) => setTimeout(resolve));
        flushAnyLibrary(http);
        for (const req of http.match('/api/v1/albums/a1')) {
          quiet = 0;
          req.flush({
            ...albumDto('a1'),
            type: 'album',
            releaseDate: null,
            mainArtists: [],
            tracks: album$.songs.map((id) => ({ ...trackDto(id), mainArtists: [artistDto('desh')], featuredArtists: [] })),
          });
        }
        for (const req of http.match((r) => r.url === '/api/v1/tracks/batch')) {
          quiet = 0;
          const ids = req.request.params.getAll('ids') ?? [];
          req.flush(ids.map((id) => trackDto(id, 'a1', { albumId: null, mainArtists: [artistDto('azahriah')] })));
        }
        for (const req of http.match((r) => r.url === '/api/v1/tracks/batch/lyrics')) {
          const ids = req.request.params.getAll('ids') ?? [];
          req.flush(ids.filter((id) => sung.has(id)).map((id) => plainLyricsDto(id)));
        }
        for (const req of http.match((r) => r.url === '/api/v1/me/downloads/tracks')) {
          quiet = 0;
          const ids = req.request.params.getAll('ids') ?? [];
          asked.push(ids);
          if (refuse) {
            req.flush({ title: 'Download.PremiumRequired' }, { status: 403, statusText: 'Forbidden' });
          } else {
            req.flush({ tracks: ids.map((trackId) => ({ trackId, hlsUrl: `/audio/${trackId}/media_1.m3u8` })), validUntilUtc: inAMonth });
          }
        }
        for (const req of http.match((r) => r.method === 'PUT')) {
          req.flush(null);
        }
      }
    };
    await settle();
    return {
      ...fakes,
      auth: auth.mock,
      http,
      downloads,
      download,
      settle,
      connected,
      store: TestBed.inject(DownloadStore),
      toast: () => TestBed.inject(ToastService).current()?.text,
      sung,
      setSongs: (next: string[]) => (album$.songs = next),
      refuse: () => (refuse = true),
      asked: () => asked.splice(0),
    };
  }

  afterEach(() => vi.useRealTimers());

  it('downloads an album song by song and saves it to the library', async () => {
    const { downloads, download, store, storage, settle, asked } = await setup();
    const toggle = vi.spyOn(TestBed.inject(SavedAlbums), 'toggle');
    expect(downloads.status(album)).toBeNull();
    void downloads.add(album);
    await settle();

    expect(asked()).toEqual([['t1', 't2']]); // One request for all of them.
    expect(download.mock.calls.map(([source]) => source)).toEqual(['/audio/t1/media_1.m3u8', '/audio/t2/media_1.m3u8']);
    expect(downloads.status(album)).toEqual({ state: 'done', progress: 1 });
    expect(store.sourceOf('t2')).toBe('/audio/t2/media_1.m3u8');
    expect(storage.persist).toHaveBeenCalled();
    expect(toggle).toHaveBeenCalledWith({ id: 'a1' });
  });

  it('shows how far it is', async () => {
    const { downloads, download, settle } = await setup();
    let finish!: () => void;
    download.mockImplementationOnce(async (source, onProgress) => {
      onProgress(0.5);
      await new Promise<void>((resolve) => (finish = resolve));
      return { source, files: [source], bytes: 1 };
    });
    void downloads.add(album);
    await settle();
    expect(downloads.status(album)).toEqual({ state: 'downloading', progress: 0.25 });
    finish();
    await settle();
    expect(downloads.status(album)?.state).toBe('done');
  });

  it('is only for Premium', async () => {
    const { downloads, http } = await setup({ premium: false });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await downloads.add(album);
    expect(navigate).toHaveBeenCalledWith('/premium');
    http.expectNone('/api/v1/albums/a1');
  });

  it('follows changes: new songs come, others go', async () => {
    const { downloads, store, settle, setSongs, connected } = await setup();
    void downloads.add(album);
    await settle();
    setSongs(['t2', 't3']);
    connected.set(false);
    await settle();
    connected.set(true);
    await settle();
    expect(['t1', 't2', 't3'].map((id) => store.has(id))).toEqual([false, true, true]);
  });

  it('downloads the lyrics too, also ones that turn up later', async () => {
    const { downloads, storage, settle, sung, connected } = await setup();
    sung.add('t1');
    void downloads.add(album);
    await settle();
    expect([...storage.lyrics.keys()]).toEqual(['t1']);
    expect(storage.lyrics.get('t1')?.lines.length).toBe(3);

    sung.add('t2');
    connected.set(false);
    await settle();
    connected.set(true);
    await settle();
    expect([...storage.lyrics.keys()]).toEqual(['t1', 't2']);
  });

  it('waits for a connection', async () => {
    const { downloads, download, settle, connected } = await setup();
    download.mockImplementationOnce(async () => {
      connected.set(false);
      throw new TypeError('Failed to fetch');
    });
    void downloads.add(album);
    await settle();
    expect(downloads.status(album)).toEqual({ state: 'waiting', progress: 0 });
    connected.set(true);
    await settle();
    expect(downloads.status(album)?.state).toBe('done');
  });

  it('leaves out a song that is not there, and goes on', async () => {
    const { downloads, download, store, settle } = await setup();
    download.mockRejectedValueOnce(new SongUnavailableError('t1'));
    void downloads.add(album);
    await settle();
    expect(store.has('t1')).toBe(false);
    expect(downloads.status(album)?.state).toBe('done');
  });

  it('stops when the device is full', async () => {
    const { downloads, download, settle, toast } = await setup();
    download.mockRejectedValueOnce(new DOMException('full', 'QuotaExceededError'));
    void downloads.add(album);
    await settle();
    expect(download).toHaveBeenCalledTimes(1);
    expect(toast()).toBe("There isn't enough space on this device for more downloads.");
    expect(downloads.status(album)?.state).toBe('waiting');
  });

  it("doesn't play them any more once Premium is gone", async () => {
    const { downloads, store, settle, refuse, connected, toast } = await setup();
    void downloads.add(album);
    await settle();
    refuse();
    connected.set(false);
    await settle();
    expect(store.sourceOf('t1')).not.toBeNull();
    connected.set(true);
    await settle();
    expect(store.sourceOf('t1')).toBeNull();
    expect(store.has('t1')).toBe(true);
    expect(toast()).toBe('Your downloads need Premium. Get it again to listen to them.');
  });

  it('goes on once the user has Premium again', async () => {
    const { auth, downloads, store, settle, asked, toast } = await setup();
    void downloads.add(album);
    await settle();
    asked();

    auth.isPremium.set(false);
    await settle();
    expect(store.sourceOf('t1')).toBeNull();
    expect(toast()).toBe('Your downloads need Premium. Get it again to listen to them.');
    expect(asked()).toEqual([]);

    auth.isPremium.set(true);
    await settle();
    expect(store.sourceOf('t1')).not.toBeNull();
  });

  it('removes a download that is still on its way', async () => {
    const { downloads, download, store, settle } = await setup();
    download.mockImplementationOnce(
      (_source, _onProgress, abort) =>
        new Promise((_resolve, reject) => abort.addEventListener('abort', () => reject(new DOMException('', 'AbortError')))),
    );
    void downloads.add(album);
    await settle();
    await downloads.remove(album);
    await settle();
    expect(downloads.status(album)).toBeNull();
    expect(download).toHaveBeenCalledTimes(1);
    expect(store.songCount()).toBe(0);
  });

  it('removes them when the album leaves the library, and all of them on log out', async () => {
    const { downloads, store, storage, auth, settle } = await setup();
    void downloads.add(album);
    await settle();
    TestBed.inject(SavedAlbums).removed.next('a1');
    await settle();
    expect(store.songCount()).toBe(0);

    void downloads.add(album);
    await settle();
    expect(store.songCount()).toBe(2);
    auth.endSession();
    await settle();
    expect(store.songCount() + storage.tracks.size).toBe(0);
  });

  it('keeps them when the session only ran out', async () => {
    const { downloads, storage, auth, settle } = await setup();
    void downloads.add(album);
    await settle();
    auth.clearSession();
    await settle();
    expect(storage.tracks.size).toBe(2);
  });

  it('refreshes a playlist that was changed here', async () => {
    const { downloads, http, settle, store } = await setup();
    const revision = signal(0);
    vi.spyOn(TestBed.inject(PlaylistEditor), 'revision').mockImplementation(() => revision());
    const playlist = (ids: string[]) => ({
      id: 'p1',
      name: 'Run',
      description: null,
      ownerId: 'u1',
      ownerName: 'Aqua Studios',
      isPublic: false,
      customCoverImageId: null,
      generatedCoverImageIds: [],
      collaborators: [],
      tracks: ids.map((id, position) => ({ id, position })),
    });
    const answer = async (ids: string[]) => {
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
      http.expectOne('/api/v1/playlists/p1').flush(playlist(ids));
      http.expectOne((req) => req.url === '/api/v1/tracks/batch').flush(ids.map((id) => trackDto(id, 'a9', { albumId: null })));
      await settle();
    };
    void downloads.add({ kind: 'playlist', id: 'p1' });
    await answer(['t1']);
    expect(store.has('t1')).toBe(true);

    revision.set(1);
    TestBed.tick();
    await answer(['t1', 't5']);
    expect(store.has('t5')).toBe(true);
  });
});
