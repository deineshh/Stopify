import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { OfflinePlayDto } from '../../api/playback.dtos';
import { DownloadedCollection, DownloadedTrack } from '../../models/download.models';
import { TrackLyrics } from '../../models/lyrics.models';

const DATABASE = 'stopify.downloads';
/** 2: `plays`, 3: `lyrics`. */
const VERSION = 3;
const STORES = ['owner', 'collections', 'tracks', 'plays', 'lyrics'] as const;
type StoreName = (typeof STORES)[number];

/** Whose downloads they are, and until when they may be played without a connection. */
export interface DownloadOwner {
  userId: string;
  validUntil: number;
}

export interface StoredDownloads {
  owner: DownloadOwner | null;
  collections: readonly DownloadedCollection[];
  tracks: readonly DownloadedTrack[];
}

/**
 * What's downloaded, and what the user listened to without a connection, in the browser's
 * database (IndexedDB). The songs' files are in the `AudioCache`.
 */
@Injectable({ providedIn: 'root' })
export class DownloadStorage {
  readonly supported = isPlatformBrowser(inject(PLATFORM_ID)) && 'indexedDB' in globalThis;
  private database?: Promise<IDBDatabase>;

  async load(): Promise<StoredDownloads> {
    const transaction = (await this.open()).transaction(['owner', 'collections', 'tracks']);
    const [owners, collections, tracks] = await Promise.all([
      result<DownloadOwner[]>(transaction.objectStore('owner').getAll()),
      result<DownloadedCollection[]>(transaction.objectStore('collections').getAll()),
      result<DownloadedTrack[]>(transaction.objectStore('tracks').getAll()),
    ]);
    return { owner: owners[0] ?? null, collections, tracks };
  }

  async saveOwner(owner: DownloadOwner): Promise<void> {
    await this.write('owner', (store) => store.put(owner));
  }

  async saveCollection(collection: DownloadedCollection): Promise<void> {
    await this.write('collections', (store) => store.put(collection));
  }

  async deleteCollection({ kind, id }: Pick<DownloadedCollection, 'kind' | 'id'>): Promise<void> {
    await this.write('collections', (store) => store.delete([kind, id]));
  }

  async saveTrack(track: DownloadedTrack): Promise<void> {
    await this.write('tracks', (store) => store.put(track));
  }

  async deleteTracks(ids: Iterable<string>): Promise<void> {
    await this.write('tracks', (store) => [...ids].forEach((id) => store.delete(id)));
  }

  /** The songs whose lyrics are here. */
  async lyricsIds(): Promise<string[]> {
    return result<string[]>((await this.open()).transaction('lyrics').objectStore('lyrics').getAllKeys());
  }

  async loadLyrics(trackId: string): Promise<TrackLyrics | null> {
    const store = (await this.open()).transaction('lyrics').objectStore('lyrics');
    return (await result<{ lyrics: TrackLyrics } | undefined>(store.get(trackId)))?.lyrics ?? null;
  }

  async saveLyrics(lyricsByTrack: ReadonlyMap<string, TrackLyrics>): Promise<void> {
    await this.write('lyrics', (store) => lyricsByTrack.forEach((lyrics, trackId) => store.put({ trackId, lyrics })));
  }

  async deleteLyrics(trackIds: Iterable<string>): Promise<void> {
    await this.write('lyrics', (store) => [...trackIds].forEach((id) => store.delete(id)));
  }

  async savePlay(play: OfflinePlayDto): Promise<void> {
    await this.write('plays', (store) => store.put(play));
  }

  async loadPlays(): Promise<OfflinePlayDto[]> {
    return result<OfflinePlayDto[]>((await this.open()).transaction('plays').objectStore('plays').getAll());
  }

  async deletePlays(ids: Iterable<string>): Promise<void> {
    await this.write('plays', (store) => [...ids].forEach((id) => store.delete(id)));
  }

  async clear(): Promise<void> {
    await Promise.all(STORES.map((name) => this.write(name, (store) => store.clear())));
  }

  /** Asks the browser not to delete it when the device runs out of space. It may say no. */
  async persist(): Promise<void> {
    await navigator.storage?.persist?.();
  }

  private async write(name: StoreName, change: (store: IDBObjectStore) => unknown): Promise<void> {
    const transaction = (await this.open()).transaction(name, 'readwrite');
    change(transaction.objectStore(name));
    await new Promise<void>((resolve, reject) => {
      transaction.oncomplete = () => resolve();
      transaction.onerror = transaction.onabort = () => reject(transaction.error);
    });
  }

  private open(): Promise<IDBDatabase> {
    this.database ??= new Promise((resolve, reject) => {
      const request = indexedDB.open(DATABASE, VERSION);
      request.onupgradeneeded = ({ oldVersion }) => {
        const database = request.result;
        if (oldVersion < 1) {
          database.createObjectStore('owner', { keyPath: 'userId' });
          database.createObjectStore('collections', { keyPath: ['kind', 'id'] });
          database.createObjectStore('tracks', { keyPath: 'id' });
        }
        if (oldVersion < 2) {
          database.createObjectStore('plays', { keyPath: 'id' });
        }
        if (oldVersion < 3) {
          database.createObjectStore('lyrics', { keyPath: 'trackId' });
        }
      };
      request.onsuccess = () => {
        const database = request.result;
        // A newer Stopify in another tab waits for this one to let go.
        database.onversionchange = () => {
          database.close();
          this.database = undefined;
        };
        resolve(database);
      };
      request.onerror = () => {
        this.database = undefined; // Try again next time.
        reject(request.error);
      };
    });
    return this.database;
  }
}

function result<T>(request: IDBRequest): Promise<T> {
  return new Promise((resolve, reject) => {
    request.onsuccess = () => resolve(request.result as T);
    request.onerror = () => reject(request.error);
  });
}
