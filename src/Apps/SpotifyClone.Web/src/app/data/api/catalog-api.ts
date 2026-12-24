import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { Page, PageRequest, fetchByIds, toPage } from '@core/api/pagination';
import {
  AlbumDetailsDto,
  AlbumSummaryDto,
  ArtistDetailsDto,
  ArtistSummaryDto,
  GenreDetailsDto,
  GenreSummaryDto,
  MoodSummaryDto,
  PlaylistDetailsDto,
  PlaylistSummaryDto,
  SearchResultsDto,
  TrackDetailsDto,
  TrackSummaryDto,
} from './catalog.dtos';
import { GenreKind } from '../models/catalog.models';

type QueryValue = string | number | boolean | readonly string[] | null | undefined;
type Query = Record<string, QueryValue>;

/** What the API takes in one lookup by id. */
const MAX_TRACK_IDS = 100;
const MAX_ALBUM_IDS = 50;

export interface AlbumFilters {
  ids?: readonly string[];
  title?: string;
  type?: string;
  mainArtistIds?: readonly string[];
  genreIds?: readonly string[];
  moodIds?: readonly string[];
}

export interface ArtistFilters {
  name?: string;
  genreIds?: readonly string[];
  moodIds?: readonly string[];
}

export interface TrackFilters {
  title?: string;
  albumId?: string;
  mainArtistIds?: readonly string[];
  genreIds?: readonly string[];
}

/** The API's `PlaylistType` (case-sensitive in filters). */
export type PlaylistType = 'UserCreated' | 'LikedTracks' | 'ArchivedTracks';

export interface PlaylistFilters {
  name?: string;
  ownerId?: string;
  isPublic?: boolean;
  /** Playlists any of these users collaborate on. */
  collaboratorIds?: readonly string[];
}

/**
 * Typed HTTP client for the read side of the Catalog, Playlists and Search modules.
 * Returns API DTOs; `CatalogService` turns them into view models.
 */
@Injectable({ providedIn: 'root' })
export class CatalogApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  albums(filters: AlbumFilters = {}, page: PageRequest = {}): Observable<Page<AlbumSummaryDto>> {
    return this.list<AlbumSummaryDto>('/albums', { ...filters }, page);
  }

  album(id: string): Observable<AlbumDetailsDto> {
    return this.http.get<AlbumDetailsDto>(this.url(`/albums/${encodeURIComponent(id)}`));
  }

  /** Any number of albums, in no particular order. Ones the user can't see are left out. */
  albumsByIds(ids: readonly string[]): Observable<AlbumSummaryDto[]> {
    return fetchByIds(ids, MAX_ALBUM_IDS, (batch) =>
      this.albums({ ids: batch }, { pageSize: MAX_ALBUM_IDS }).pipe(map((page) => page.items)),
    );
  }

  artists(filters: ArtistFilters = {}, page: PageRequest = {}): Observable<Page<ArtistSummaryDto>> {
    return this.list<ArtistSummaryDto>('/artists', { ...filters }, page);
  }

  artist(id: string): Observable<ArtistDetailsDto> {
    return this.http.get<ArtistDetailsDto>(this.url(`/artists/${encodeURIComponent(id)}`));
  }

  /** The artists whose songs are played the most. Can be fewer than `limit`: only ones somebody played. */
  popularArtists(limit: number): Observable<ArtistSummaryDto[]> {
    return this.http.get<ArtistSummaryDto[]>(this.url('/artists/popular'), { params: toParams({ limit }) });
  }

  /** An artist's songs, the most played first, then the ones nobody has played yet (at most 100). */
  artistTopTracks(id: string, limit: number): Observable<TrackSummaryDto[]> {
    return this.http.get<TrackSummaryDto[]>(this.url(`/artists/${encodeURIComponent(id)}/top-tracks`), {
      params: toParams({ limit }),
    });
  }

  tracks(filters: TrackFilters = {}, page: PageRequest = {}): Observable<Page<TrackSummaryDto>> {
    return this.list<TrackSummaryDto>('/tracks', { ...filters }, page);
  }

  track(id: string): Observable<TrackDetailsDto> {
    return this.http.get<TrackDetailsDto>(this.url(`/tracks/${encodeURIComponent(id)}`));
  }

  /** Any number of tracks, in the order given. Ones that don't exist (any more) are left out. */
  tracksByIds(ids: readonly string[]): Observable<TrackSummaryDto[]> {
    return fetchByIds(ids, MAX_TRACK_IDS, (batch) =>
      this.http.get<TrackSummaryDto[]>(this.url('/tracks/batch'), { params: toParams({ ids: batch }) }),
    );
  }

  /** Songs with the same artists, genres or moods, the most similar first (at most 100). */
  relatedTracks(id: string, limit: number): Observable<TrackSummaryDto[]> {
    return this.http.get<TrackSummaryDto[]>(this.url(`/tracks/${encodeURIComponent(id)}/related`), {
      params: toParams({ limit }),
    });
  }

  genres(page: PageRequest = {}): Observable<Page<GenreSummaryDto>> {
    return this.list<GenreSummaryDto>('/genres', {}, page);
  }

  moods(page: PageRequest = {}): Observable<Page<MoodSummaryDto>> {
    return this.list<MoodSummaryDto>('/moods', {}, page);
  }

  /** A genre or a mood. */
  genre(kind: GenreKind, id: string): Observable<GenreDetailsDto> {
    return this.http.get<GenreDetailsDto>(this.url(`/${kind}s/${encodeURIComponent(id)}`));
  }

  /** The songs of a genre or a mood, in the same order as an artist's (at most 100). */
  genreTopTracks(kind: GenreKind, id: string, limit: number): Observable<TrackSummaryDto[]> {
    return this.http.get<TrackSummaryDto[]>(this.url(`/${kind}s/${encodeURIComponent(id)}/top-tracks`), {
      params: toParams({ limit }),
    });
  }

  playlists(filters: PlaylistFilters = {}, page: PageRequest = {}): Observable<Page<PlaylistSummaryDto>> {
    return this.list<PlaylistSummaryDto>('/playlists', { ...filters }, page);
  }

  playlist(id: string): Observable<PlaylistDetailsDto> {
    return this.http.get<PlaylistDetailsDto>(this.url(`/playlists/${encodeURIComponent(id)}`));
  }

  /**
   * The signed-in user's playlists. `type` picks a kind (`LikedTracks` is the Liked Songs system
   * playlist the API creates for every account; `UserCreated` the ones they made).
   */
  myPlaylists(page: PageRequest = {}, filters: { type?: PlaylistType } = {}): Observable<Page<PlaylistSummaryDto>> {
    return this.list<PlaylistSummaryDto>('/me/playlists', { ...filters }, page);
  }

  search(term: string, limit = 20): Observable<SearchResultsDto> {
    return this.http.get<SearchResultsDto>(this.url('/search'), {
      params: toParams({ searchTerm: term, limit }),
    });
  }

  private list<T>(path: string, filters: Query, page: PageRequest): Observable<Page<T>> {
    return this.http
      .get<T[]>(this.url(path), { params: toParams({ ...filters, ...page }), observe: 'response' })
      .pipe(map((response) => toPage(response.body, response.headers, page)));
  }
}

/** ASP.NET binds arrays from repeated keys (`mainArtistIds=a&mainArtistIds=b`). */
function toParams(query: Query): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === '') {
      continue;
    }
    if (Array.isArray(value)) {
      for (const item of value) {
        params = params.append(key, item);
      }
    } else {
      params = params.set(key, String(value));
    }
  }
  return params;
}
