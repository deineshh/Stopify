import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, throwError } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { toApiError } from '@core/api/api-error';
import { Page, PageRequest, pageParams, toPage } from '@core/api/pagination';
import { PlaybackControl } from '@core/playback/playback-signals';
import { ArtistSummaryDto, TrackSummaryDto } from './catalog.dtos';
import {
  DeviceDto,
  OfflinePlayDto,
  PlaybackQueueDto,
  PlaybackSessionDto,
  PlaybackStreamDto,
  RecentlyPlayedDto,
  RepeatModeDto,
  StartPlaybackRequestDto,
} from './playback.dtos';

/**
 * Typed client for the Streaming module's playback session (`/me/playback`). The session lives
 * on the server, so every control is also sent there; the browser only plays the stream it returns.
 */
@Injectable({ providedIn: 'root' })
export class PlaybackApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** The user's session, or null when they have never played anything (204; older APIs sent 404). */
  session(): Observable<PlaybackSessionDto | null> {
    return this.http.get<PlaybackSessionDto>(this.url('/me/playback')).pipe(
      catchError((error: unknown) => {
        const apiError = toApiError(error);
        return apiError.status === 404 ? of(null) : throwError(() => apiError);
      }),
    );
  }

  play(request: StartPlaybackRequestDto): Observable<PlaybackStreamDto> {
    return this.http.post<PlaybackStreamDto>(this.url('/me/playback/play'), request);
  }

  /** The user's devices that are online, this one too. */
  devices(): Observable<DeviceDto[]> {
    return this.http.get<DeviceDto[]>(this.url('/me/playback/devices'));
  }

  /**
   * Goes on playing on another device (which is told to start), or on this one: it gets the
   * stream of the session's song, at the position it is at now.
   */
  transfer(deviceId: string, targetDeviceId: string): Observable<PlaybackStreamDto> {
    return this.http.put<PlaybackStreamDto>(this.url('/me/playback/device'), { deviceId, targetDeviceId });
  }

  /** Tells the device that's playing what to do. */
  control(deviceId: string, control: PlaybackControl): Observable<void> {
    return this.http.post<void>(this.url('/me/playback/control'), { deviceId, ...control });
  }

  /** Says how loud this device is (0–100), for the others to show. */
  reportVolume(deviceId: string, volume: number): Observable<void> {
    return this.http.put<void>(this.url('/me/playback/volume'), { deviceId, volume: Math.round(volume) });
  }

  resume(deviceId: string): Observable<void> {
    return this.http.post<void>(this.url('/me/playback/resume'), { deviceId });
  }

  pause(deviceId: string): Observable<void> {
    return this.http.post<void>(this.url('/me/playback/pause'), { deviceId });
  }

  /** Records progress without moving playback (ignored unless this device is the active one). */
  sync(deviceId: string, positionMs: number): Observable<void> {
    return this.http.patch<void>(this.url('/me/playback/sync'), { deviceId, positionMs: Math.round(positionMs) });
  }

  seek(deviceId: string, positionMs: number): Observable<void> {
    return this.http.patch<void>(this.url('/me/playback/seek'), { deviceId, positionMs: Math.round(positionMs) });
  }

  /** The next song, or `trackId` further down the queue. */
  next(deviceId: string, trackId?: string): Observable<PlaybackStreamDto> {
    return this.http.post<PlaybackStreamDto>(this.url('/me/playback/next'), { deviceId, trackId });
  }

  previous(deviceId: string): Observable<PlaybackStreamDto> {
    return this.http.post<PlaybackStreamDto>(this.url('/me/playback/previous'), { deviceId });
  }

  toggleShuffle(deviceId: string): Observable<boolean> {
    return this.http
      .patch<{ isShuffled: boolean }>(this.url('/me/playback/shuffle'), { deviceId })
      .pipe(map((response) => response.isShuffled));
  }

  /** Cycles Off → All → Track and returns the new mode. */
  toggleRepeat(deviceId: string): Observable<RepeatModeDto> {
    return this.http
      .patch<{ repeatMode: RepeatModeDto }>(this.url('/me/playback/repeat'), { deviceId })
      .pipe(map((response) => response.repeatMode));
  }

  queue(): Observable<PlaybackQueueDto> {
    return this.http.get<PlaybackQueueDto>(this.url('/me/playback/queue'));
  }

  addToQueue(trackId: string): Observable<void> {
    return this.http.post<void>(this.url('/me/playback/queue'), { trackId });
  }

  /** Adds the songs of an album or a playlist, in order. */
  addManyToQueue(trackIds: readonly string[]): Observable<void> {
    return this.http.post<void>(this.url('/me/playback/queue/batch'), { trackIds });
  }

  removeFromQueue(trackId: string): Observable<void> {
    return this.http.delete<void>(this.url(`/me/playback/queue/${encodeURIComponent(trackId)}`));
  }

  /** What the user has played the most in the last four weeks. */
  topTracks(limit: number): Observable<TrackSummaryDto[]> {
    return this.http.get<TrackSummaryDto[]>(this.url('/me/top/tracks'), { params: { limit } });
  }

  /** Who the user has listened to the most in the last four weeks. */
  topArtists(limit: number): Observable<ArtistSummaryDto[]> {
    return this.http.get<ArtistSummaryDto[]>(this.url('/me/top/artists'), { params: { limit } });
  }

  /** Adds what was played without a connection to the history. */
  recordPlays(plays: readonly OfflinePlayDto[]): Observable<void> {
    return this.http.post<void>(this.url('/me/playback/history'), { plays });
  }

  /** The albums, playlists and artists the user played from, each once, the last played first. */
  recentlyPlayed(page: PageRequest = {}): Observable<Page<RecentlyPlayedDto>> {
    return this.http
      .get<RecentlyPlayedDto[]>(this.url('/me/playback/history'), { params: pageParams(page), observe: 'response' })
      .pipe(map((response) => toPage(response.body, response.headers, page)));
  }
}
