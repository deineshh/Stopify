import { TestBed } from '@angular/core/testing';
import { DownloadedCollection } from '../../models/download.models';
import { DOWNLOADS_CHANNEL, DownloadStore } from './download-store';
import { fakeDownloads } from '../../../testing/downloads.fakes';

describe('DownloadStore', () => {
  const album = (id: string, trackIds: string[], addedAt = 1) =>
    ({ kind: 'album', id, addedAt, view: { id, title: id, tracks: trackIds.map((trackId) => ({ id: trackId })) } }) as unknown as DownloadedCollection;
  const track = (id: string) => ({ id, source: `/audio/${id}/media_1.m3u8`, files: [`/audio/${id}/media_1.m3u8`], bytes: 100 });

  async function setup(userId = 'u1') {
    const fakes = fakeDownloads();
    const tabs = Object.assign(new EventTarget(), { postMessage: vi.fn() });
    TestBed.configureTestingModule({ providers: [...fakes.providers, { provide: DOWNLOADS_CHANNEL, useValue: tabs }] });
    const store = TestBed.inject(DownloadStore);
    await store.open(userId);
    const add = async (id: string) => {
      fakes.cache.files.set(track(id).source, new Blob());
      await store.saveTrack(track(id));
    };
    return { ...fakes, store, tabs, add };
  }

  it('plays a song from this device while Premium is confirmed', async () => {
    const { store, add } = await setup();
    await add('t1');
    expect(store.has('t1')).toBe(true);
    expect(store.sourceOf('t1')).toBeNull();

    await store.setValidUntil(Date.now() + 1000);
    expect(store.sourceOf('t1')).toBe('/audio/t1/media_1.m3u8');
    expect(store.sourceOf('t2')).toBeNull();
    await store.setValidUntil(0);
    expect(store.sourceOf('t1')).toBeNull();
  });

  it('keeps a song until the last album with it is gone', async () => {
    const { store, storage, cache, add } = await setup();
    await store.saveCollection(album('a1', ['t1', 't2'], 1));
    await store.saveCollection(album('a2', ['t2'], 2));
    await add('t1');
    await add('t2');
    expect(store.collections().map(({ id }) => id)).toEqual(['a2', 'a1']);
    expect(store.bytes()).toBe(200);

    await store.removeCollection({ kind: 'album', id: 'a1' });
    expect([store.has('t1'), store.has('t2')]).toEqual([false, true]);
    expect([...storage.tracks.keys()]).toEqual(['t2']);
    expect([...cache.files.keys()]).toEqual([track('t2').source]);
  });

  it('keeps the lyrics of downloaded songs only', async () => {
    const { store, storage } = await setup();
    const lyrics = { synced: false, provider: null, lines: [{ text: 'A line', startMs: null }] };
    await store.saveCollection(album('a1', ['t1', 't2', 't3']));
    expect(await store.songsWithoutLyrics()).toEqual(['t1', 't2', 't3']);

    await store.updateLyrics(new Map([['t1', lyrics], ['t2', lyrics], ['t9', lyrics]]));
    expect(await store.lyrics('t1')).toEqual(lyrics);
    expect(await store.songsWithoutLyrics()).toEqual(['t3']);
    expect(storage.lyrics.has('t9')).toBe(false);

    // Somebody took them away.
    await store.updateLyrics(new Map([['t2', null]]));
    expect(await store.lyrics('t2')).toBeNull();

    await store.removeCollection({ kind: 'album', id: 'a1' });
    expect(storage.lyrics.size).toBe(0);
  });

  it("deletes someone else's downloads", async () => {
    const { store, storage, cache, add } = await setup();
    await store.setValidUntil(5);
    await store.saveCollection(album('a1', ['t1']));
    await add('t1');

    await store.open('u1');
    expect(store.songCount()).toBe(1);
    await store.open('u2');
    expect(store.songCount()).toBe(0);
    expect(storage.collections.size + storage.tracks.size + cache.files.size).toBe(0);
  });

  it('deletes what is left of a song that was never finished', async () => {
    const { store, cache, add } = await setup();
    await add('t1');
    cache.files.set('/audio/t9/1/chunk_001.m4s', new Blob());
    await store.removeLeftovers();
    expect([...cache.files.keys()]).toEqual([track('t1').source]);
  });

  it('hears about changes in other tabs, and tells them about its own', async () => {
    const { store, storage, tabs, add } = await setup();
    await add('t1');
    expect(tabs.postMessage).toHaveBeenCalled();

    const changed = new Promise<void>((resolve) => store.changedElsewhere.subscribe(resolve));
    storage.tracks.set('t2', track('t2'));
    tabs.dispatchEvent(new MessageEvent('message', { data: 'changed' }));
    await changed;
    expect(store.has('t2')).toBe(true);
  });
});
