import { DestroyRef, Injectable, InjectionToken, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ReplaySubject, Subject } from 'rxjs';
import { AudioCache } from '@core/playback/audio-cache';
import { Track } from '../../models/catalog.models';
import { DownloadRef, DownloadedCollection, DownloadedTrack } from '../../models/download.models';
import { TrackLyrics } from '../../models/lyrics.models';
import { DownloadStorage } from './download-storage';

/** Tells the other tabs of this browser that the downloads have changed. Null where there are none. */
export const DOWNLOADS_CHANNEL = new InjectionToken<BroadcastChannel | null>('DOWNLOADS_CHANNEL', {
  providedIn: 'root',
  factory: () =>
    isPlatformBrowser(inject(PLATFORM_ID)) && typeof BroadcastChannel === 'function'
      ? new BroadcastChannel('stopify.downloads')
      : null,
});

/**
 * What's downloaded on this device: albums, playlists and their songs. A song that's in several of
 * them is here once. `Downloads` is what fills it.
 */
@Injectable({ providedIn: 'root' })
export class DownloadStore {
  private readonly storage = inject(DownloadStorage);
  private readonly cache = inject(AudioCache);
  private readonly tabs = inject(DOWNLOADS_CHANNEL);

  readonly supported = this.storage.supported && this.cache.supported;

  private readonly collectionsByKey = signal<ReadonlyMap<string, DownloadedCollection>>(new Map());
  private readonly tracks = signal<ReadonlyMap<string, DownloadedTrack>>(new Map());
  private readonly owner = signal<{ userId: string; validUntil: number } | null>(null);

  /** The last one added first. */
  readonly collections = computed(() => [...this.collectionsByKey().values()].sort((a, b) => b.addedAt - a.addedAt));
  private readonly songs = computed(
    () => new Map(this.collections().flatMap(({ view }) => view.tracks.map((track) => [track.id, track] as const))),
  );
  readonly songCount = computed(() => this.tracks().size);
  readonly bytes = computed(() => [...this.tracks().values()].reduce((total, track) => total + track.bytes, 0));

  /** The user's downloads are known from now on (also for who comes later). */
  readonly opened = new ReplaySubject<void>(1);
  /** Another tab changed something. It's in here already. */
  readonly changedElsewhere = new Subject<void>();

  constructor() {
    const onMessage = () => void this.load().then(() => this.changedElsewhere.next());
    this.tabs?.addEventListener('message', onMessage);
    inject(DestroyRef).onDestroy(() => this.tabs?.removeEventListener('message', onMessage));
  }

  find({ kind, id }: DownloadRef): DownloadedCollection | undefined {
    return this.collectionsByKey().get(keyOf({ kind, id }));
  }

  /** A song of a downloaded album or playlist, as its page last showed it. */
  track(trackId: string): Track | undefined {
    return this.songs().get(trackId);
  }

  has(trackId: string): boolean {
    return this.tracks().has(trackId);
  }

  /** What to play a downloaded song from. Null if it isn't downloaded, or Premium couldn't be checked for too long. */
  sourceOf(trackId: string): string | null {
    return this.isValid() ? (this.tracks().get(trackId)?.source ?? null) : null;
  }

  isValid(): boolean {
    return (this.owner()?.validUntil ?? 0) > Date.now();
  }

  /** Loads the user's downloads. Someone else's on this device are deleted. */
  async open(userId: string): Promise<void> {
    if (!this.supported) {
      return;
    }
    await this.load();
    if (this.owner() && this.owner()!.userId !== userId) {
      await this.clear();
    }
    if (!this.owner()) {
      this.owner.set({ userId, validUntil: 0 });
    }
    this.opened.next();
  }

  /** The API has said until when they may be played; 0 if the user has no Premium any more. */
  async setValidUntil(validUntil: number): Promise<void> {
    const owner = this.owner();
    if (owner) {
      this.owner.set({ ...owner, validUntil });
      await this.storage.saveOwner({ ...owner, validUntil });
    }
  }

  /** Asks the browser to keep them when the device runs out of space. */
  persist(): Promise<void> {
    return this.storage.persist();
  }

  async saveCollection(collection: DownloadedCollection): Promise<void> {
    this.collectionsByKey.update((all) => new Map(all).set(keyOf(collection), collection));
    await this.storage.saveCollection(collection);
    this.tellTabs();
  }

  async saveTrack(track: DownloadedTrack): Promise<void> {
    await this.storage.saveTrack(track);
    this.tracks.update((all) => new Map(all).set(track.id, track));
    this.tellTabs();
  }

  /** The lyrics of a downloaded song. Null if it has none, or they aren't here. */
  lyrics(trackId: string): Promise<TrackLyrics | null> {
    return this.storage.loadLyrics(trackId);
  }

  /** The latest lyrics of songs, for those that are in a downloaded album or playlist. Null: it has none any more. */
  async updateLyrics(lyricsByTrack: ReadonlyMap<string, TrackLyrics | null>): Promise<void> {
    const downloaded = [...lyricsByTrack].filter(([trackId]) => this.songs().has(trackId));
    if (!downloaded.length) {
      return;
    }
    try {
      await this.storage.saveLyrics(new Map(downloaded.flatMap(([id, lyrics]) => (lyrics ? [[id, lyrics]] : []))));
      await this.storage.deleteLyrics(downloaded.flatMap(([id, lyrics]) => (lyrics ? [] : [id])));
    } catch {
      // Without a connection there are older ones, or none.
    }
  }

  /** The songs of downloaded albums and playlists whose lyrics aren't here. */
  async songsWithoutLyrics(): Promise<string[]> {
    const here = new Set(await this.storage.lyricsIds());
    return [...this.songs().keys()].filter((id) => !here.has(id));
  }

  async removeCollection(ref: DownloadRef): Promise<void> {
    this.collectionsByKey.update((all) => {
      const next = new Map(all);
      next.delete(keyOf(ref));
      return next;
    });
    await this.storage.deleteCollection(ref);
    await this.removeUnusedTracks();
  }

  /** Songs that aren't in any downloaded album or playlist any more. */
  async removeUnusedTracks(): Promise<void> {
    const used = this.songs();
    const unused = [...this.tracks().values()].filter((track) => !used.has(track.id));
    this.tracks.update((all) => new Map([...all].filter(([id]) => used.has(id))));
    await this.storage.deleteTracks(unused.map((track) => track.id));
    await this.storage.deleteLyrics((await this.storage.lyricsIds()).filter((id) => !used.has(id)));
    await this.cache.delete(unused.flatMap((track) => track.files));
    this.tellTabs();
  }

  /** Deletes what's left of songs that were never finished. Not while one is on its way. */
  async removeLeftovers(): Promise<void> {
    await this.cache.keepOnly(new Set([...this.tracks().values()].flatMap((track) => track.files)));
  }

  async clear(): Promise<void> {
    this.collectionsByKey.set(new Map());
    this.tracks.set(new Map());
    this.owner.set(null);
    if (this.supported) {
      await Promise.all([this.storage.clear(), this.cache.clear()]);
      this.tellTabs();
    }
  }

  private async load(): Promise<void> {
    const { owner, collections, tracks } = await this.storage.load();
    this.owner.set(owner);
    this.collectionsByKey.set(new Map(collections.map((collection) => [keyOf(collection), collection])));
    this.tracks.set(new Map(tracks.map((track) => [track.id, track])));
  }

  private tellTabs(): void {
    this.tabs?.postMessage('changed');
  }
}

function keyOf({ kind, id }: DownloadRef): string {
  return `${kind}:${id}`;
}
