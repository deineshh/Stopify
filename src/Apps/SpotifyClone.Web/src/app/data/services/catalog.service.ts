import { Injectable, inject } from '@angular/core';
import { Observable, catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { Page } from '@core/api/pagination';
import { CatalogApi } from '../api/catalog-api';
import { PlaybackApi } from '../api/playback-api';
import { ArtistSummaryDto, TrackSummaryDto } from '../api/catalog.dtos';
import { albumToCard, artistToCard, genreToTile, playlistToCard, searchToViewModels } from '../api/catalog.mappers';
import { Genre, GenreKind, MediaCard, MediaShelf, ShortcutItem, Track } from '../models/catalog.models';
import { GenreView } from '../models/collection.models';
import { PlaybackTarget } from '../models/player.models';
import { TrackLookup } from './track-lookup.service';

export type ShelfCategory = 'music' | 'podcasts';

export interface HomeShelf extends MediaShelf {
  category: ShelfCategory;
}

/** The part of Home that depends on who is looking. */
export interface HomePicks {
  /** The top grid. */
  shortcuts: readonly ShortcutItem[];
  /** The albums, playlists and artists the user played from, the last played first (none for guests). */
  recentlyPlayed: readonly MediaCard[];
}

export interface TopResult {
  id: string;
  name: string;
  type: string;
  cover: string;
  shape: 'rounded' | 'circle';
  link: readonly string[];
  /** What its play button starts. */
  target: PlaybackTarget | null;
}

export interface SearchResults {
  query: string;
  topResult: TopResult | null;
  songs: readonly Track[];
  artists: readonly MediaCard[];
  albums: readonly MediaCard[];
  playlists: readonly MediaCard[];
  profiles: readonly MediaCard[];
  genres: readonly Genre[];
}

const SHELF_SIZE = 12;
const SHORTCUT_COUNT = 8;
const GENRE_TRACKS = 50;

/**
 * Home, browse and search. The API has no recommendations endpoint yet, so the home feed is
 * composed from the list endpoints; each shelf fails (and disappears) on its own.
 */
@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly api = inject(CatalogApi);
  private readonly playback = inject(PlaybackApi);
  private readonly lookup = inject(TrackLookup);

  getHomeShelves(): Observable<readonly HomeShelf[]> {
    return forkJoin({
      albums: this.api.albums({}, { pageSize: SHELF_SIZE }).pipe(orEmptyPage()),
      popularArtists: this.api.popularArtists(SHELF_SIZE).pipe(catchError(() => of<ArtistSummaryDto[]>([]))),
      artists: this.api.artists({}, { pageSize: SHELF_SIZE }).pipe(orEmptyPage()),
      playlists: this.api.playlists({ isPublic: true }, { pageSize: SHELF_SIZE }).pipe(orEmptyPage()),
    }).pipe(
      map(({ albums, popularArtists, artists, playlists }) =>
        [
          shelf('new-releases', 'New releases', albums.items.map(albumToCard), 'music', 'Fresh music on Stopify'),
          shelf('artists', 'Popular artists', topUp(popularArtists, artists.items).map(artistToCard), 'music'),
          shelf('playlists', 'Playlists for you', playlists.items.map(playlistToCard), 'music'),
        ].filter((item) => item.items.length > 0),
      ),
    );
  }

  /**
   * The top grid shows what the user played last, topped up with their own playlists; guests get
   * the newest albums. What fails to load is left out.
   */
  getHomePicks(signedIn: boolean): Observable<HomePicks> {
    if (!signedIn) {
      return this.api.albums({}, { pageSize: SHORTCUT_COUNT }).pipe(
        orEmptyPage(),
        map((page) => ({ shortcuts: page.items.map(albumToCard).map(toShortcut), recentlyPlayed: [] })),
      );
    }
    return forkJoin({
      history: this.playback.recentlyPlayed({ pageSize: SHELF_SIZE }).pipe(orEmptyPage()),
      playlists: this.api.myPlaylists({ pageSize: SHORTCUT_COUNT }).pipe(orEmptyPage()),
    }).pipe(
      map(({ history, playlists }) => {
        const recentlyPlayed = history.items.flatMap(({ album, playlist, artist }) => {
          if (album) {
            return [albumToCard(album)];
          }
          if (playlist) {
            return [playlistToCard(playlist)];
          }
          return artist ? [artistToCard(artist)] : [];
        });
        const played = new Set(recentlyPlayed.map((card) => card.id));
        const others = playlists.items.filter((playlist) => !played.has(playlist.id)).map(playlistToCard);
        return { shortcuts: [...recentlyPlayed, ...others].slice(0, SHORTCUT_COUNT).map(toShortcut), recentlyPlayed };
      }),
    );
  }

  /** Browse tiles: genres first, then moods. */
  getGenres(): Observable<readonly Genre[]> {
    return forkJoin([
      this.api.genres({ pageSize: 50 }).pipe(orEmptyPage()),
      this.api.moods({ pageSize: 50 }).pipe(orEmptyPage()),
    ]).pipe(
      map(([genres, moods]) => [
        ...genres.items.map((genre) => genreToTile('genre', genre, '')),
        ...moods.items.map((mood) => genreToTile('mood', mood, '')),
      ]),
    );
  }

  /** What fails to load is left out, unless it's the genre (or the mood) itself. */
  getGenre(kind: GenreKind, id: string): Observable<GenreView> {
    const filters = kind === 'genre' ? { genreIds: [id] } : { moodIds: [id] };
    return forkJoin({
      genre: this.api.genre(kind, id),
      tracks: this.api.genreTopTracks(kind, id, GENRE_TRACKS).pipe(catchError(() => of<TrackSummaryDto[]>([]))),
      artists: this.api.artists(filters, { pageSize: SHELF_SIZE }).pipe(orEmptyPage()),
      albums: this.api.albums(filters, { pageSize: SHELF_SIZE }).pipe(orEmptyPage()),
    }).pipe(
      switchMap(({ genre, tracks, artists, albums }) => {
        const popularArtists = new Map(tracks.flatMap((track) => track.mainArtists).map((artist) => [artist.id, artist]));
        return this.lookup.tracks(tracks).pipe(
          map((popularTracks) => ({
            ...genreToTile(kind, { id: genre.id, name: genre.name, coverImageId: genre.cover?.imageId ?? null }, ''),
            popularTracks,
            shelves: [
              shelf('artists', 'Popular artists', topUp([...popularArtists.values()], artists.items).map(artistToCard), 'music'),
              shelf('albums', 'New releases', albums.items.map(albumToCard), 'music'),
            ].filter((item) => item.items.length > 0),
          })),
        );
      }),
    );
  }

  search(query: string): Observable<SearchResults> {
    return this.api.search(query, 20).pipe(
      map((dto) => {
        const view = searchToViewModels(dto);
        return {
          query,
          topResult: pickTopResult(query, view),
          songs: view.tracks,
          artists: view.artists,
          albums: view.albums,
          playlists: view.playlists,
          profiles: view.profiles,
          genres: view.genres,
        };
      }),
    );
  }
}

function shelf(id: string, title: string, items: MediaCard[], category: ShelfCategory, eyebrow?: string): HomeShelf {
  return { id, title, eyebrow, items, category };
}

/** The most popular artists, then others that nobody has played yet if there are too few. */
function topUp(popular: readonly ArtistSummaryDto[], others: readonly ArtistSummaryDto[]): ArtistSummaryDto[] {
  const ids = new Set(popular.map((artist) => artist.id));
  return [...popular, ...others.filter((artist) => !ids.has(artist.id))].slice(0, SHELF_SIZE);
}

function toShortcut(card: MediaCard): ShortcutItem {
  const kind = card.kind === 'playlist' || card.kind === 'artist' ? card.kind : 'album';
  return { id: card.id, title: card.title ?? '', cover: card.cover, link: [`/${kind}`, card.id], target: { kind, id: card.id } };
}

/** Artists beat albums beat songs, like the search page of the mockup. */
function pickTopResult(query: string, view: ReturnType<typeof searchToViewModels>): TopResult | null {
  const [artist] = view.artists;
  if (artist) {
    return { id: artist.id, name: artist.title ?? '', type: 'Artist', cover: artist.cover, shape: 'circle', link: ['/artist', artist.id], target: { kind: 'artist', id: artist.id } };
  }
  const [album] = view.albums;
  if (album) {
    return { id: album.id, name: album.title ?? '', type: 'Album', cover: album.cover, shape: 'rounded', link: ['/album', album.id], target: { kind: 'album', id: album.id } };
  }
  const [track] = view.tracks;
  if (track) {
    return {
      id: track.id,
      name: track.title,
      type: 'Song',
      cover: track.cover,
      shape: 'rounded',
      link: track.album.id ? ['/album', track.album.id] : [],
      target: { kind: 'search', query, trackIds: view.tracks.map((song) => song.id), trackId: track.id },
    };
  }
  return null;
}

function orEmptyPage<T>() {
  return catchError<Page<T>, Observable<Page<T>>>(() =>
    of({ items: [], page: 1, pageSize: 0, hasNextPage: false, hasPreviousPage: false, totalCount: 0 }),
  );
}
