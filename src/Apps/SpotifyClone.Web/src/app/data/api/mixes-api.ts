import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { AlbumSummaryDto } from './catalog.dtos';
import { MixDetailsDto, MixDto } from './playback.dtos';

/** Typed client for what's made for the user from what they listen to. New ones every day. */
@Injectable({ providedIn: 'root' })
export class MixesApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** Empty until the user has played a few songs. */
  mixes(): Observable<MixDto[]> {
    return this.http.get<MixDto[]>(this.url('/me/mixes'));
  }

  mix(id: string): Observable<MixDetailsDto> {
    return this.http.get<MixDetailsDto>(this.url(`/me/mixes/${encodeURIComponent(id)}`));
  }

  /** Albums with songs they have never played, like the ones they do. */
  recommendedAlbums(limit: number): Observable<AlbumSummaryDto[]> {
    return this.http.get<AlbumSummaryDto[]>(this.url('/me/recommendations/albums'), { params: { limit } });
  }
}
