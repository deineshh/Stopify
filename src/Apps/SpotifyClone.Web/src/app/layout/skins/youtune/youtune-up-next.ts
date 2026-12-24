import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Track } from '@data/models/catalog.models';
import { PlaybackTarget } from '@data/models/player.models';
import { NowPlayingService } from '@data/services/now-playing.service';
import { PlayerService } from '@data/services/player.service';
import { SidebarTrackRow } from '@shared/ui/sidebar-track-row/sidebar-track-row';

/**
 * YouTune's "Up next" list: where it's playing from, the current song and the queue. Used by the
 * desktop player page and the phone player's sheet. Loads the queue while it's shown.
 */
@Component({
  selector: 'app-youtune-up-next',
  imports: [RouterLink, SidebarTrackRow],
  templateUrl: './youtune-up-next.html',
  styleUrl: './youtune-up-next.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class YoutuneUpNext {
  protected readonly player = inject(PlayerService);
  protected readonly nowPlaying = inject(NowPlayingService);

  constructor() {
    inject(DestroyRef).onDestroy(this.nowPlaying.openQueueView());
  }

  /** A queued song plays the same album, playlist, artist or search from that song. */
  protected rowTarget(track: Track): PlaybackTarget | null {
    const context = this.player.context();
    return context ? { ...context, trackId: track.id } : null;
  }
}
