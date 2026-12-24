import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { Lyrics, LyricsLine } from '../models/lyrics.models';
import { TrackLyricsDto } from './catalog.dtos';

/** Typed client for a track's lyrics (`/tracks/{id}/lyrics`): everyone reads, its owner and admins write. */
@Injectable({ providedIn: 'root' })
export class LyricsApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** `null` when the track has no lyrics (the API answers 204). */
  lyrics(trackId: string): Observable<Lyrics | null> {
    return this.http
      .get<TrackLyricsDto | null>(this.path(trackId))
      .pipe(map((lyrics) => (lyrics ? { synced: lyrics.isSynced, lines: lyrics.lines } : null)));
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
