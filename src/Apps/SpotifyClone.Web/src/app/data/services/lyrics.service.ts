import { Injectable, computed, inject } from '@angular/core';
import { EMPTY, Observable, catchError, defer, distinctUntilChanged, map, merge, of, startWith, switchMap, take, tap } from 'rxjs';
import { apiResource } from '@core/connection/api-resource';
import { Connection } from '@core/connection/connection';
import { LyricsApi } from '../api/lyrics-api';
import { LyricsLine, TrackLyrics } from '../models/lyrics.models';
import { DownloadStore } from './downloads/download-store';
import { PlayerService } from './player.service';

/** The browser reports the position about four times a second: half of that keeps lines on time on average. */
const LEAD_MS = 125;

/**
 * The current song's lyrics and the line being sung. Loaded once per song; a downloaded song's
 * lyrics are on this device and only brought up to date.
 */
@Injectable({ providedIn: 'root' })
export class LyricsService {
  private readonly api = inject(LyricsApi);
  private readonly player = inject(PlayerService);
  private readonly downloads = inject(DownloadStore);
  private readonly connection = inject(Connection);

  private readonly resource = apiResource({
    params: () => this.player.track()?.id,
    stream: ({ params: id }) => this.load(id),
  });
  readonly lyrics = computed(() => (this.resource.hasValue() ? this.resource.value() : null));
  readonly loading = computed(() => this.resource.isLoading() && this.connection.online());
  /** Or there's no connection: then they come once there is one. */
  readonly failed = computed(() => !!this.resource.error() || (this.resource.isLoading() && !this.connection.online()));
  /** The current song has lyrics. */
  readonly available = computed(() => this.lyrics() !== null);

  /** Index of the line being sung: -1 before the first one, and for lyrics that aren't synced. */
  readonly activeLine = computed(() => {
    const lyrics = this.lyrics();
    if (!lyrics?.synced) {
      return -1;
    }
    // The lines are in the order they're sung, so the last one that started is being sung.
    const position = this.player.positionSeconds() * 1000 + LEAD_MS;
    return lyrics.lines.filter((line) => line.startMs !== null && line.startMs <= position).length - 1;
  });

  /** Moves the song to a line of synced lyrics. */
  seekTo(line: LyricsLine): void {
    if (line.startMs !== null) {
      this.player.seekToSeconds(line.startMs / 1000);
    }
  }

  /** Loads the current song's lyrics again: after an error, or when they were edited. */
  reload(): void {
    this.resource.reload();
  }

  private load(trackId: string): Observable<TrackLyrics | null> {
    const latest = this.api
      .lyrics(trackId)
      .pipe(tap((lyrics) => void this.downloads.updateLyrics(new Map([[trackId, lyrics]]))));
    return this.downloaded(trackId).pipe(
      switchMap((here) =>
        here
          ? latest.pipe(
              catchError(() => EMPTY),
              startWith(here),
              distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)),
            )
          : latest,
      ),
    );
  }

  private downloaded(trackId: string): Observable<TrackLyrics | null> {
    const find = defer(() => (this.downloads.has(trackId) ? this.downloads.lyrics(trackId) : of(null))).pipe(
      catchError(() => of(null)),
    );
    // An app that opens without a connection knows the song before it knows what's downloaded.
    return this.connection.online()
      ? find
      : merge(this.downloads.opened.pipe(switchMap(() => find)), this.connection.whenOnline().pipe(map(() => null))).pipe(take(1));
  }
}
