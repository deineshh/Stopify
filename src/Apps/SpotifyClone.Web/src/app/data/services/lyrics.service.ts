import { Injectable, computed, inject } from '@angular/core';
import { apiResource } from '@core/connection/api-resource';
import { Connection } from '@core/connection/connection';
import { LyricsApi } from '../api/lyrics-api';
import { LyricsLine } from '../models/lyrics.models';
import { PlayerService } from './player.service';

/** The browser reports the position about four times a second: half of that keeps lines on time on average. */
const LEAD_MS = 125;

/** The current song's lyrics and the line being sung. Loaded once per song. */
@Injectable({ providedIn: 'root' })
export class LyricsService {
  private readonly api = inject(LyricsApi);
  private readonly player = inject(PlayerService);
  private readonly connection = inject(Connection);

  private readonly resource = apiResource({
    params: () => this.player.track()?.id,
    stream: ({ params: id }) => this.api.lyrics(id),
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
}
