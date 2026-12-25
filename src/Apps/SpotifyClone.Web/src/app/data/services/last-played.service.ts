import { Injectable, computed, effect, inject, linkedSignal, untracked } from '@angular/core';
import { map } from 'rxjs';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { PlaybackApi } from '../api/playback-api';
import { RecentlyPlayedDto } from '../api/playback.dtos';
import { PlayerService } from './player.service';

/** The most the API returns at once; what was played before that is sorted by when it was added. */
const HISTORY_SIZE = 50;

/** When the signed-in user last played each album, playlist and artist ("Recents" in Your Library). */
@Injectable({ providedIn: 'root' })
export class LastPlayed {
  private readonly auth = inject(AuthStore);
  private readonly api = inject(PlaybackApi);
  private readonly player = inject(PlayerService);

  private readonly history = apiResource({
    params: () => this.auth.user()?.id,
    stream: () => this.api.recentlyPlayed({ pageSize: HISTORY_SIZE }).pipe(map((page) => new Map(page.items.flatMap(toEntry)))),
  });

  /** Played on this device since the history was loaded; forgotten when the account changes. */
  private readonly playedHere = linkedSignal<string | undefined, ReadonlyMap<string, number>>({
    source: () => this.auth.user()?.id,
    computation: () => new Map(),
  });

  private readonly times = computed<ReadonlyMap<string, number>>(
    () => new Map([...(this.history.hasValue() ? this.history.value() : []), ...this.playedHere()]),
  );

  constructor() {
    effect(() => {
      const context = this.player.context();
      if (this.player.isPlaying() && context && context.kind !== 'search' && context.kind !== 'radio') {
        const { id } = context;
        untracked(() => this.playedHere.update((played) => new Map(played).set(id, Date.now())));
      }
    });
  }

  /** In milliseconds since 1970; 0 if it's not known. */
  of(id: string): number {
    return this.times().get(id) ?? 0;
  }
}

function toEntry({ album, playlist, artist, playedAtUtc }: RecentlyPlayedDto): [string, number][] {
  const id = (album ?? playlist ?? artist)?.id;
  return id ? [[id, Date.parse(playedAtUtc)]] : [];
}
