import { AudioCache } from '@core/playback/audio-cache';
import { OfflinePlayDto } from '@data/api/playback.dtos';
import { DownloadedCollection, DownloadedTrack } from '@data/models/download.models';
import { TrackLyrics } from '@data/models/lyrics.models';
import { DownloadOwner, DownloadStorage } from '@data/services/downloads/download-storage';

/** `DownloadStorage` in memory (the tests' DOM has no IndexedDB). */
export class FakeDownloadStorage {
  readonly supported = true;
  owner: DownloadOwner | null = null;
  readonly collections = new Map<string, DownloadedCollection>();
  readonly tracks = new Map<string, DownloadedTrack>();
  readonly plays = new Map<string, OfflinePlayDto>();
  readonly lyrics = new Map<string, TrackLyrics>();
  readonly persist = vi.fn(async () => undefined);

  async load() {
    return { owner: this.owner, collections: [...this.collections.values()], tracks: [...this.tracks.values()] };
  }

  async saveOwner(owner: DownloadOwner) {
    this.owner = owner;
  }

  async saveCollection(collection: DownloadedCollection) {
    this.collections.set(`${collection.kind}:${collection.id}`, collection);
  }

  async deleteCollection({ kind, id }: Pick<DownloadedCollection, 'kind' | 'id'>) {
    this.collections.delete(`${kind}:${id}`);
  }

  async saveTrack(track: DownloadedTrack) {
    this.tracks.set(track.id, track);
  }

  async deleteTracks(ids: Iterable<string>) {
    [...ids].forEach((id) => this.tracks.delete(id));
  }

  async lyricsIds() {
    return [...this.lyrics.keys()];
  }

  async loadLyrics(trackId: string) {
    return this.lyrics.get(trackId) ?? null;
  }

  async saveLyrics(lyricsByTrack: ReadonlyMap<string, TrackLyrics>) {
    lyricsByTrack.forEach((lyrics, trackId) => this.lyrics.set(trackId, lyrics));
  }

  async deleteLyrics(trackIds: Iterable<string>) {
    [...trackIds].forEach((id) => this.lyrics.delete(id));
  }

  async savePlay(play: OfflinePlayDto) {
    this.plays.set(play.id, play);
  }

  async loadPlays() {
    return [...this.plays.values()];
  }

  async deletePlays(ids: Iterable<string>) {
    [...ids].forEach((id) => this.plays.delete(id));
  }

  async clear() {
    this.owner = null;
    this.collections.clear();
    this.tracks.clear();
    this.plays.clear();
    this.lyrics.clear();
  }
}

/** `AudioCache` in memory. */
export class FakeAudioCache {
  readonly supported = true;
  readonly files = new Map<string, Blob>();

  async match(url: string) {
    const file = this.files.get(url);
    // Not a real Response: Node's doesn't take the blobs of the tests' DOM.
    return file && ({ blob: async () => file } as Response);
  }

  readonly put = vi.fn(async (url: string, content: Blob) => {
    this.files.set(url, content);
  });

  async delete(urls: Iterable<string>) {
    [...urls].forEach((url) => this.files.delete(url));
  }

  async keepOnly(urls: ReadonlySet<string>) {
    await this.delete([...this.files.keys()].filter((url) => !urls.has(url)));
  }

  async clear() {
    this.files.clear();
  }
}

/** Downloads that work: a device with space, and nothing on it yet. */
export function fakeDownloads() {
  const storage = new FakeDownloadStorage();
  const cache = new FakeAudioCache();
  return {
    storage,
    cache,
    providers: [
      { provide: DownloadStorage, useValue: storage },
      { provide: AudioCache, useValue: cache },
    ],
  };
}
