import { TestBed } from '@angular/core/testing';
import { SongUnavailableError, TrackDownloader } from './track-downloader';
import { fakeDownloads } from '../../../testing/downloads.fakes';

const PLAYLIST = '#EXTM3U\n#EXT-X-MAP:URI="1/init.mp4"\n#EXTINF:10,\n1/chunk_001.m4s\n#EXTINF:5,\n1/chunk_002.m4s\n#EXT-X-ENDLIST';

describe('TrackDownloader', () => {
  const files: Record<string, string> = {
    '/audio/a1/media_1.m3u8': PLAYLIST,
    '/audio/a1/1/init.mp4': 'init',
    '/audio/a1/1/chunk_001.m4s': 'first',
    '/audio/a1/1/chunk_002.m4s': 'second',
  };

  function setup(answer = (url: string) => (url in files ? new Response(files[url]) : new Response(null, { status: 404 }))) {
    const fakes = fakeDownloads();
    TestBed.configureTestingModule({ providers: fakes.providers });
    const fetch = vi.fn(async (url: string, _options?: RequestInit) => answer(url));
    vi.stubGlobal('fetch', fetch);
    const progress: number[] = [];
    const download = (signal = new AbortController().signal) =>
      TestBed.inject(TrackDownloader).download('/audio/a1/media_1.m3u8', (share) => progress.push(share), signal);
    return { ...fakes, fetch, progress, download };
  }

  afterEach(() => vi.unstubAllGlobals());

  it('keeps every file, the playlist last', async () => {
    const { cache, progress, download } = setup();
    const track = await download();
    expect(track.files).toEqual(Object.keys(files));
    expect(track.bytes).toBe(PLAYLIST.length + 4 + 5 + 6);
    expect([...cache.files.keys()].sort()).toEqual(Object.keys(files).sort());
    expect(cache.put.mock.calls.at(-1)![0]).toBe('/audio/a1/media_1.m3u8');
    expect(progress.at(-1)).toBe(1);
  });

  it('goes on where it was interrupted', async () => {
    const { cache, fetch, download } = setup();
    cache.files.set('/audio/a1/1/chunk_001.m4s', new Blob(['first']));
    const track = await download();
    expect(fetch.mock.calls.map(([url]) => url)).not.toContain('/audio/a1/1/chunk_001.m4s');
    expect(track.bytes).toBe(PLAYLIST.length + 15);
  });

  it('is not complete without all the files', async () => {
    const { cache, download } = setup((url) => (url.endsWith('chunk_002.m4s') ? new Response(null, { status: 403 }) : new Response(files[url])));
    await expect(download()).rejects.toBeInstanceOf(SongUnavailableError);
    expect(cache.files.has('/audio/a1/media_1.m3u8')).toBe(false);
  });

  it('can be tried again after a bad gateway', async () => {
    const { download } = setup(() => new Response(null, { status: 502 }));
    await expect(download()).rejects.toBeInstanceOf(TypeError);
  });
});
