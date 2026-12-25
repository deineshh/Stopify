import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { LyricsLine, TrackLyrics } from '../models/lyrics.models';
import { LyricsSuggestionDto, TrackLyricsDto } from './catalog.dtos';

/** Typed client for a track's lyrics (`/tracks/{id}/lyrics`): everyone reads, its owner and admins write. */
@Injectable({ providedIn: 'root' })
export class LyricsApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** `null` when the track has no lyrics (the API answers 204). */
  lyrics(trackId: string): Observable<TrackLyrics | null> {
    return this.http.get<TrackLyricsDto | null>(this.path(trackId)).pipe(map(toLyrics));
  }

  /** Looks the lyrics up in a public database, without saving them. `null` when it has none. */
  suggestion(trackId: string): Observable<TrackLyrics | null> {
    return this.http.get<LyricsSuggestionDto | null>(`${this.path(trackId)}/suggestion`).pipe(map(toLyrics));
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

function toLyrics(dto: LyricsSuggestionDto | null): TrackLyrics | null {
  return dto && { synced: dto.isSynced, provider: dto.provider, lines: dto.lines };
}
