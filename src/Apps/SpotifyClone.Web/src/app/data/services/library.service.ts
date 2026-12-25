import { Injectable, computed, effect, inject, linkedSignal, signal } from '@angular/core';
import { forkJoin, map } from 'rxjs';
import { AuthStore } from '@core/auth/auth.store';
import { Connection } from '@core/connection/connection';
import { imageUrl } from '@core/api/media';
import { orElse } from '@core/api/or-else';
import { apiResource } from '@core/connection/api-resource';
import { CatalogApi } from '../api/catalog-api';
import { PlaylistSummaryDto } from '../api/catalog.dtos';
import { LIBRARY_SORTS, LIKED_SONGS_COVER, LibraryFilter, LibraryItem, LibrarySort } from '../models/library.models';
import { DownloadStore } from './downloads/download-store';
import { downloadToLibraryItem } from './downloads/downloaded-views';
import { FollowedArtists } from './followed-artists.service';
import { LastPlayed } from './last-played.service';
import { LikedSongs } from './liked-songs.service';
import { SavedAlbums } from './saved-albums.service';
import { SavedPlaylists } from './saved-playlists.service';

/** The API returns at most this many playlists per page; more than enough for a sidebar. */
const LIBRARY_PAGE_SIZE = 50;

const SORT_KEY = 'stopify.librarySort';

/**
 * The signed-in user's library ("Your Library" sidebar): their playlists, then the ones they
 * collaborate on or saved, the artists they follow and the albums they saved. Loads when a
 * session starts and is dropped on sign-out.
 */
@Injectable({ providedIn: 'root' })
export class LibraryService {
  private readonly api = inject(CatalogApi);
  private readonly auth = inject(AuthStore);
  private readonly likedSongs = inject(LikedSongs);
  private readonly lastPlayed = inject(LastPlayed);
  private readonly savedPlaylists = inject(SavedPlaylists);
  private readonly followedArtists = inject(FollowedArtists);
  private readonly savedAlbums = inject(SavedAlbums);
  private readonly downloads = inject(DownloadStore);
  private readonly connection = inject(Connection);
  private readonly entries = [this.savedPlaylists, this.followedArtists, this.savedAlbums];

  /**
   * Bumped by `reload()`. It's part of the request on purpose: `resource.reload()` is dropped when
   * it lands between a response arriving and being applied, so two quick changes could leave the
   * library stale. A new request always runs, and cancels an older one still in flight.
   */
  private readonly version = signal(0);

  /** Keyed on the user id: idle (no request) while signed out, reloads when the account changes. */
  private readonly playlists = apiResource({
    params: () => {
      const userId = this.auth.user()?.id;
      return userId ? { userId, version: this.version() } : undefined;
    },
    stream: ({ params }) =>
      forkJoin([
        this.api.myPlaylists({ pageSize: LIBRARY_PAGE_SIZE }).pipe(map((page) => page.items)),
        // A failure here shouldn't hide the user's own playlists.
        this.api
          .playlists({ collaboratorIds: [params.userId] }, { pageSize: LIBRARY_PAGE_SIZE })
          .pipe(
            map((page) => page.items),
            orElse<PlaylistSummaryDto[]>([]),
          ),
      ]).pipe(
        map(([own, shared]) => {
          const ownIds = new Set(own.map((playlist) => playlist.id));
          return [
            ...own.map((playlist) => ({ playlist, collaborative: false })),
            ...shared.filter((playlist) => !ownIds.has(playlist.id)).map((playlist) => ({ playlist, collaborative: true })),
          ];
        }),
      ),
  });

  /** The last loaded list, kept on screen while a newer one loads; empty once signed out. */
  private readonly loaded = linkedSignal<readonly LoadedPlaylist[] | undefined, readonly LoadedPlaylist[]>({
    source: () => {
      if (this.playlists.hasValue()) {
        return this.playlists.value();
      }
      return this.auth.user() ? undefined : [];
    },
    computation: (playlists, previous) => playlists ?? previous?.value ?? [],
  });

  readonly filter = signal<LibraryFilter | null>(null);
  readonly query = signal('');
  /** Remembered on this device. */
  readonly sort = signal(readStoredSort());

  readonly isLoading = computed(
    () => this.connection.online() && [this.playlists, ...this.entries].some((list) => list.isLoading()),
  );
  readonly error = computed(() => [this.playlists, ...this.entries].find((list) => list.error())?.error());

  /** Liked Songs first (pinned, like Spotify), then the other playlists in the API's order, artists and albums. */
  readonly items = computed<readonly LibraryItem[]>(() => {
    const user = this.auth.user();
    const likedId = this.likedSongs.playlistId();
    const items = this.loaded().map(({ playlist, collaborative }) => {
      const item = toLibraryItem(playlist, playlist.ownerId === user?.id ? user.displayName : undefined, collaborative);
      if (playlist.id !== likedId) {
        return item;
      }
      // Like any other playlist row ("Playlist • <owner>"), with Spotify's Liked Songs cover.
      return withLikedSongsLook(item);
    });
    const ids = new Set(items.map((item) => item.id));
    const all = [
      ...items.filter((item) => item.likedSongs),
      ...items.filter((item) => !item.likedSongs),
      // One the user became a collaborator of is in the list already.
      ...this.savedPlaylists.items().filter((item) => !ids.has(item.id)),
      ...this.followedArtists.items(),
      ...this.savedAlbums.items(),
    ];
    return this.connection.online() ? all : [...all, ...this.downloadsNotIn(all)];
  });

  /** Without a connection only what's downloaded is known, unless the rest was loaded before. */
  private downloadsNotIn(items: readonly LibraryItem[]): LibraryItem[] {
    const userId = this.auth.user()?.id;
    const ids = new Set(items.map((item) => item.id));
    return this.downloads
      .collections()
      .filter(({ id }) => userId && !ids.has(id))
      .map((collection) => downloadToLibraryItem(collection, userId))
      .map((item) => (item.likedSongs ? withLikedSongsLook(item) : item));
  }

  /**
   * Playlists offered under "Add to playlist": the user's own and collaborative ones. Liked Songs
   * has its own save button and menu item, like on Spotify.
   */
  readonly editablePlaylists = computed(() =>
    this.items().filter((item) => item.kind === 'playlist' && !item.likedSongs && (item.owned || item.collaborative)),
  );

  readonly visibleItems = computed(() => {
    const filter = this.filter();
    const query = this.query().trim().toLowerCase();
    return this.sorted().filter(
      (item) =>
        (filter === null || this.matches(item, filter)) &&
        (query === '' || item.title.toLowerCase().includes(query)),
    );
  });

  /** Liked Songs stays on top in every order. */
  private readonly sorted = computed(() => {
    const compare = this.comparers[this.sort()];
    const pinned = (item: LibraryItem) => (item.likedSongs ? 0 : 1);
    return [...this.items()].sort((a, b) => pinned(a) - pinned(b) || compare(a, b));
  });

  private readonly comparers: Record<LibrarySort, (a: LibraryItem, b: LibraryItem) => number> = {
    recents: (a, b) => this.lastUsed(b) - this.lastUsed(a),
    alphabetical: byTitle,
    creator: (a, b) => creator(a).localeCompare(creator(b)) || byTitle(a, b),
  };

  constructor() {
    effect(() => storeSort(this.sort()));
  }

  toggleFilter(filter: LibraryFilter): void {
    this.filter.update((current) => (current === filter ? null : filter));
  }

  /** Loads the playlists again (after a change), and whatever couldn't be loaded before. */
  reload(): void {
    this.version.update((version) => version + 1);
    for (const entries of this.entries) {
      if (entries.error()) {
        entries.reload();
      }
    }
  }

  private matches({ kind, id }: LibraryItem, filter: LibraryFilter): boolean {
    return filter === 'downloaded' ? kind !== 'artist' && !!this.downloads.find({ kind, id }) : kind === filterToKind[filter];
  }

  /** The last time the user played it, or added it if that was later. */
  private lastUsed({ id, addedAt }: LibraryItem): number {
    return Math.max(this.lastPlayed.of(id), addedAt);
  }
}

interface LoadedPlaylist {
  playlist: PlaylistSummaryDto;
  /** Someone else's playlist the user collaborates on. */
  collaborative: boolean;
}

function withLikedSongsLook(item: LibraryItem): LibraryItem {
  return { ...item, likedSongs: true, cover: LIKED_SONGS_COVER, hasCustomCover: false };
}

function byTitle(a: LibraryItem, b: LibraryItem): number {
  return a.title.localeCompare(b.title);
}

/** Who made it: an artist themselves, an album's artists or a playlist's owner. */
function creator(item: LibraryItem): string {
  return item.kind === 'artist' ? item.title : (item.subtitle ?? '');
}

function readStoredSort(): LibrarySort {
  try {
    const stored = globalThis.localStorage?.getItem(SORT_KEY);
    return LIBRARY_SORTS.find((sort) => sort.id === stored)?.id ?? 'recents';
  } catch {
    return 'recents';
  }
}

function storeSort(sort: LibrarySort): void {
  try {
    globalThis.localStorage?.setItem(SORT_KEY, sort);
  } catch {
    // Storage full or blocked: the order just isn't remembered.
  }
}

const filterToKind: Record<Exclude<LibraryFilter, 'downloaded'>, LibraryItem['kind']> = {
  playlists: 'playlist',
  artists: 'artist',
  albums: 'album',
};

function toLibraryItem(playlist: PlaylistSummaryDto, ownerName: string | undefined, collaborative: boolean): LibraryItem {
  return {
    id: playlist.id,
    title: playlist.name,
    kind: 'playlist',
    cover: imageUrl(playlist.customCover?.imageId ?? playlist.generatedCoverImageIds[0], '') || undefined,
    addedAt: Date.parse(playlist.createdAtUtc),
    // The API doesn't return the owner's name, so other people's playlists say how they're yours.
    subtitle: ownerName ?? (collaborative ? 'Collaborative' : undefined),
    link: ['/playlist', playlist.id],
    owned: ownerName !== undefined,
    collaborative,
    isPublic: playlist.isPublic,
    description: playlist.description,
    hasCustomCover: !!playlist.customCover,
  };
}
