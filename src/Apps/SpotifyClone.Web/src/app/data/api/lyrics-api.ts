import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { fetchByIds } from '@core/api/pagination';
import { LyricsLine, TrackLyrics } from '../models/lyrics.models';
import { LyricsSuggestionDto, TrackLyricsDto } from './catalog.dtos';

/** The API's limit for one request. */
const MAX_TRACK_IDS = 100;

/** Typed client for a track's lyrics (`/tracks/{id}/lyrics`): everyone reads, its owner and admins write. */
@Injectable({ providedIn: 'root' })
export class LyricsApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** `null` when the track has no lyrics (the API answers 204). */
  lyrics(trackId: string): Observable<TrackLyrics | null> {
    return this.http.get<TrackLyricsDto | null>(this.path(trackId)).pipe(map((dto) => dto && toLyrics(dto)));
  }

  /** The lyrics of many tracks by track ID, in as few requests as possible. Ones without lyrics are missing. */
  lyricsOf(trackIds: readonly string[]): Observable<Map<string, TrackLyrics>> {
    return fetchByIds(trackIds, MAX_TRACK_IDS, (batch) =>
      this.http.get<TrackLyricsDto[]>(this.url('/tracks/batch/lyrics'), {
        params: new HttpParams({ fromObject: { ids: batch } }),
      }),
    ).pipe(map((dtos) => new Map(dtos.map((dto) => [dto.trackId, toLyrics(dto)]))));
  }

  /** Looks the lyrics up in a public database, without saving them. `null` when it has none. */
  suggestion(trackId: string): Observable<TrackLyrics | null> {
    return this.http
      .get<LyricsSuggestionDto | null>(`${this.path(trackId)}/suggestion`)
      .pipe(map((dto) => dto && toLyrics(dto)));
  }

  /** Adds lyrics, or replaces the ones the track has. */
  update(trackId: string, lines: readonly LyricsLine[]): Observable<void> {
    return this.http.put<void>(this.path(trackId), { lines });
  }

  delete(trackId: string): Observable<void> {
    return this.http.delete<void>(this.path(trackId));
  }

  private path(trackId: string): string {
    return this.url(`/tracks/${encodeURIComponent(trackId)}/lyrics`);
  }
}

function toLyrics({ isSynced, provider, lines }: LyricsSuggestionDto): TrackLyrics {
  return { synced: isSynced, provider, lines };
}
