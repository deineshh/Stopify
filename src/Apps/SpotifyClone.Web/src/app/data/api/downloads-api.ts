import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { DownloadQuality } from '../models/download.models';

/** `GET /me/downloads/tracks` */
export interface TrackDownloadsDto {
  /** Songs that aren't available are left out. */
  tracks: readonly { trackId: string; hlsUrl: string }[];
  /** Until when they may be played without asking again. */
  validUntilUtc: string;
}

/** The most songs in one request. */
export const MAX_DOWNLOAD_TRACK_IDS = 100;

/** Typed client for downloads. Fails with `Download.PremiumRequired` (403) without Premium. */
@Injectable({ providedIn: 'root' })
export class DownloadsApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** Without songs it only says whether the user may (still) download, and until when. */
  tracks(ids: readonly string[], quality: DownloadQuality): Observable<TrackDownloadsDto> {
    const params = ids.reduce((all, id) => all.append('ids', id), new HttpParams().set('quality', quality));
    return this.http.get<TrackDownloadsDto>(this.url('/me/downloads/tracks'), { params });
  }
}
