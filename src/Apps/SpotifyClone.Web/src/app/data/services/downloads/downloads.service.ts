import { DestroyRef, Injectable, PLATFORM_ID, effect, inject, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { Connection } from '@core/connection/connection';
import { ToastService } from '@core/notifications/toast.service';
import { DownloadsApi, MAX_DOWNLOAD_TRACK_IDS } from '../../api/downloads-api';
import { LyricsApi } from '../../api/lyrics-api';
import { DownloadQuality, DownloadRef, DownloadStatus, DownloadedCollection } from '../../models/download.models';
import { CollectionService } from '../collection.service';
import { LikedSongs } from '../liked-songs.service';
import { PlaylistEditor } from '../playlist-editor.service';
import { SavedAlbums } from '../saved-albums.service';
import { SavedPlaylists } from '../saved-playlists.service';
import { TrackLookup } from '../track-lookup.service';
import { DownloadStore } from './download-store';
import { SongUnavailableError, TrackDownloader } from './track-downloader';

const QUALITY_KEY = 'stopify.downloadQuality';
/** Only one tab of a browser downloads at a time. */
const LOCK = 'stopify.downloads';
/** Wait before going on when the files couldn't be reached although there's a connection. */
const RETRY_MS = 30_000;

/**
 * Downloads albums and playlists to this device, one song after the other, and keeps them up to
 * date: when a playlist changes, its download does too. Only for Premium, which the API checks
 * every time. What's interrupted goes on the next time the app is open and online.
 */
@Injectable({ providedIn: 'root' })
export class Downloads {
  private readonly store = inject(DownloadStore);
  private readonly downloader = inject(TrackDownloader);
  private readonly api = inject(DownloadsApi);
  private readonly lyrics = inject(LyricsApi);
  private readonly pages = inject(CollectionService);
  private readonly lookup = inject(TrackLookup);
  private readonly editor = inject(PlaylistEditor);
  private readonly likedSongs = inject(LikedSongs);
  private readonly savedAlbums = inject(SavedAlbums);
  private readonly savedPlaylists = inject(SavedPlaylists);
  private readonly auth = inject(AuthStore);
  private readonly connection = inject(Connection);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  /** For the songs downloaded from now on. Remembered on this device. */
  readonly quality = signal(readStoredQuality());

  private readonly running = signal(false);
  /** The song on its way, and how much of it is here (0–1). */
  private readonly current = signal<{ trackId: string; share: number; abort: AbortController } | null>(null);
  /** Songs the API doesn't have. Asked for again the next time the app starts. */
  private readonly unavailable = signal<ReadonlySet<string>>(new Set());
  /** Where to get the songs from. */
  private readonly sources = new Map<string, string>();
  /** Playlist revisions that the downloads are up to date with (see `PlaylistEditor`). */
  private readonly revisions = new Map<string, number>();
  private retryTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID)) || !this.store.supported) {
      return;
    }
    effect(() => storeQuality(this.quality()));
    effect(() => {
      const userId = this.auth.user()?.id;
      const premium = this.auth.isPremium();
      const online = this.connection.online();
      untracked(() => {
        if (userId) {
          void this.store.open(userId).then(() => (online ? this.update(premium) : undefined));
        } else {
          this.stop();
        }
      });
    });
    effect(() => {
      const changed = this.store
        .collections()
        .filter(({ kind, id }) => kind === 'playlist' && this.isRevised(id, this.editor.revision(id)));
      if (changed.length) {
        untracked(() => void this.refresh(changed).then(() => this.run()));
      }
    });
    const subscriptions = [
      // Logging out is for good: whoever uses the device next can't listen to them.
      this.auth.ended.subscribe(() => {
        this.stop();
        void this.store.clear();
      }),
      // What leaves Your Library leaves the device too.
      this.savedAlbums.removed.subscribe((id) => this.removeIfDownloaded({ kind: 'album', id })),
      this.savedPlaylists.removed.subscribe((id) => this.removeIfDownloaded({ kind: 'playlist', id })),
      this.store.changedElsewhere.subscribe(() => this.run()),
    ];
    inject(DestroyRef).onDestroy(() => {
      this.stop();
      subscriptions.forEach((subscription) => subscription.unsubscribe());
    });
  }

  /** Null if it isn't downloaded. */
  status(ref: DownloadRef): DownloadStatus | null {
    const collection = this.store.find(ref);
    if (!collection) {
      return null;
    }
    const { tracks } = collection.view;
    const left = tracks.filter((track) => this.isLeft(track.id));
    if (!left.length) {
      return { state: 'done', progress: 1 };
    }
    const current = this.current();
    const share = current && left.some((track) => track.id === current.trackId) ? current.share : 0;
    return { state: this.running() ? 'downloading' : 'waiting', progress: (tracks.length - left.length + share) / tracks.length };
  }

  /** Downloads an album or a playlist, and saves it to Your Library like Spotify does. */
  async add({ kind, id }: DownloadRef): Promise<void> {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { redirect: this.router.url } });
      return;
    }
    if (!this.auth.isPremium()) {
      void this.router.navigateByUrl('/premium');
      return;
    }
    if (!this.store.supported) {
      this.toast.show("This browser can't download music here. It needs a secure (https) address.");
      return;
    }
    if (!this.connection.online()) {
      this.toast.show("You're offline. Downloading needs a connection.");
      return;
    }
    try {
      const revision = this.editor.revision(id);
      const collection = await this.load({ kind, id }, Date.now());
      this.revisions.set(id, revision);
      await this.store.saveCollection(collection);
      void this.store.persist();
      this.saveToLibrary(collection);
      void this.downloadLyrics();
      this.run();
    } catch (error) {
      this.toast.show(
        toApiError(error).isNetworkError ? "Couldn't reach Stopify. Check your connection." : "Couldn't download this. Try again.",
      );
    }
  }

  async remove(ref: DownloadRef): Promise<void> {
    await this.store.removeCollection(ref);
    const current = this.current();
    if (current && !this.isWanted(current.trackId)) {
      current.abort.abort();
    }
  }

  async removeAll(): Promise<void> {
    for (const collection of this.store.collections()) {
      await this.remove(collection);
    }
  }

  private removeIfDownloaded(ref: DownloadRef): void {
    if (this.store.find(ref)) {
      void this.remove(ref);
    }
  }

  /** Whether the user still has Premium, and what has changed since the last time. */
  private async update(premium: boolean): Promise<void> {
    const collections = this.store.collections();
    if (!collections.length) {
      return;
    }
    if (!premium) {
      if (this.store.isValid()) {
        await this.onPremiumLost();
      }
      return;
    }
    try {
      const { validUntilUtc } = await firstValueFrom(this.api.tracks([], this.quality()));
      await this.store.setValidUntil(Date.parse(validUntilUtc));
      await this.refresh(collections);
      this.run();
    } catch (error) {
      await this.onFailed(error);
    }
  }

  /** Loads the albums and playlists again. Ones that are gone, or private now, are removed. */
  private async refresh(collections: readonly DownloadedCollection[]): Promise<void> {
    for (const collection of collections) {
      try {
        const latest = await this.load(collection, collection.addedAt);
        // Removed in the meantime?
        if (this.store.find(collection)) {
          await this.store.saveCollection(latest);
        }
      } catch (error) {
        if (toApiError(error).status === 404) {
          await this.remove(collection);
        }
      }
    }
    await this.store.removeUnusedTracks();
    void this.downloadLyrics();
  }

  /** For the songs that are here without: the lyrics of a new song can turn up later. */
  private async downloadLyrics(): Promise<void> {
    try {
      const songs = await this.store.songsWithoutLyrics();
      await this.store.updateLyrics(await firstValueFrom(this.lyrics.lyricsOf(songs)));
    } catch {
      // The songs play without them, and the next time the app starts is soon enough.
    }
  }

  private run(): void {
    if (this.running() || !this.nextTracks().length || !this.connection.online() || !this.auth.isPremium()) {
      return;
    }
    clearTimeout(this.retryTimer);
    this.running.set(true);
    void navigator.locks
      .request(LOCK, () => this.downloadAll())
      .catch((error: unknown) => this.onFailed(error))
      .finally(() => this.running.set(false));
  }

  private async downloadAll(): Promise<void> {
    for (let [trackId] = this.nextTracks(); trackId; [trackId] = this.nextTracks()) {
      const source = await this.sourceOf(trackId);
      if (source) {
        await this.download(trackId, source);
      } else {
        this.setUnavailable(trackId);
      }
    }
    await this.store.removeLeftovers();
  }

  private async download(trackId: string, source: string): Promise<void> {
    const abort = new AbortController();
    this.current.set({ trackId, share: 0, abort });
    try {
      const files = await this.downloader.download(source, (share) => this.current.set({ trackId, share, abort }), abort.signal);
      if (this.isWanted(trackId)) {
        await this.store.saveTrack({ id: trackId, ...files });
      }
    } catch (error) {
      if (error instanceof SongUnavailableError) {
        this.setUnavailable(trackId);
      } else if (!abort.signal.aborted || !this.auth.isAuthenticated()) {
        throw error;
      }
    } finally {
      this.current.set(null);
    }
  }

  /** Asks for the next songs too, so a long playlist takes few requests. */
  private async sourceOf(trackId: string): Promise<string | undefined> {
    if (!this.sources.has(trackId)) {
      const ids = this.nextTracks().slice(0, MAX_DOWNLOAD_TRACK_IDS);
      const { tracks, validUntilUtc } = await firstValueFrom(this.api.tracks(ids, this.quality()));
      await this.store.setValidUntil(Date.parse(validUntilUtc));
      tracks.forEach((track) => this.sources.set(track.trackId, track.hlsUrl));
    }
    return this.sources.get(trackId);
  }

  /** The songs that aren't here yet, in order. */
  private nextTracks(): string[] {
    const ids = this.store.collections().flatMap(({ view }) => view.tracks.map((track) => track.id));
    return [...new Set(ids)].filter((id) => this.isLeft(id));
  }

  private isLeft(trackId: string): boolean {
    return !this.store.has(trackId) && !this.unavailable().has(trackId);
  }

  private isWanted(trackId: string): boolean {
    return this.store.collections().some(({ view }) => view.tracks.some((track) => track.id === trackId));
  }

  private setUnavailable(trackId: string): void {
    this.unavailable.update((all) => new Set(all).add(trackId));
  }

  private async onFailed(error: unknown): Promise<void> {
    if (error instanceof DOMException && error.name === 'QuotaExceededError') {
      this.toast.show("There isn't enough space on this device for more downloads.");
    } else if (toApiError(error).has('Download.PremiumRequired')) {
      await this.onPremiumLost();
    } else if (this.connection.online() && this.auth.isAuthenticated()) {
      this.retryTimer = setTimeout(() => this.run(), RETRY_MS);
    }
    // Without a connection it goes on as soon as there is one.
  }

  /** They stay on the device in case the user gets it again. */
  private async onPremiumLost(): Promise<void> {
    await this.store.setValidUntil(0);
    this.toast.show('Your downloads need Premium. Get it again to listen to them.');
  }

  private stop(): void {
    clearTimeout(this.retryTimer);
    this.current()?.abort.abort();
    this.sources.clear();
    this.revisions.clear();
    this.unavailable.set(new Set());
  }

  private async load(ref: DownloadRef, addedAt: number): Promise<DownloadedCollection> {
    const collection = await this.loadLatest(ref, addedAt);
    keepCovers(collection);
    return collection;
  }

  private async loadLatest({ kind, id }: DownloadRef, addedAt: number): Promise<DownloadedCollection> {
    if (kind === 'playlist') {
      const view = await firstValueFrom(this.pages.getPlaylist(id));
      return { kind, id, addedAt, view, likedSongs: this.likedSongs.isLikedSongs(id) };
    }
    const album = await firstValueFrom(this.pages.getAlbum(id));
    // An album doesn't say who sings which song, but the player shows that.
    const songs = await firstValueFrom(this.lookup.tracksByIds(album.tracks.map((track) => track.id)));
    const songsById = new Map(songs.map((song) => [song.id, song]));
    const tracks = album.tracks.map((track) => songsById.get(track.id) ?? track);
    return { kind, id, addedAt, view: { ...album, tracks, moreBy: null } };
  }

  private saveToLibrary({ kind, id, view }: DownloadedCollection): void {
    if (kind === 'album') {
      if (!this.savedAlbums.has(id)) {
        this.savedAlbums.toggle({ id });
      }
      return;
    }
    const userId = this.auth.user()?.id;
    const inLibrary = view.ownerId === userId || view.collaborators.some((collaborator) => collaborator.id === userId);
    if (!inLibrary && !this.savedPlaylists.has(id)) {
      this.savedPlaylists.toggle({ id });
    }
  }

  private isRevised(id: string, revision: number): boolean {
    const known = this.revisions.get(id);
    this.revisions.set(id, revision);
    return known !== undefined && known !== revision;
  }
}

/** The service worker keeps every cover that's loaded (see ngsw-config.json), so they're there without a connection too. */
function keepCovers({ view }: DownloadedCollection): void {
  if (navigator.serviceWorker?.controller) {
    const covers = new Set([view.cover, ...view.tracks.map((track) => track.cover)]);
    covers.forEach((cover) => void fetch(cover).catch(() => undefined));
  }
}

function readStoredQuality(): DownloadQuality {
  try {
    return globalThis.localStorage?.getItem(QUALITY_KEY) === 'normal' ? 'normal' : 'high';
  } catch {
    return 'high';
  }
}

function storeQuality(quality: DownloadQuality): void {
  try {
    globalThis.localStorage?.setItem(QUALITY_KEY, quality);
  } catch {
    // Storage full or blocked: it just isn't remembered.
  }
}
