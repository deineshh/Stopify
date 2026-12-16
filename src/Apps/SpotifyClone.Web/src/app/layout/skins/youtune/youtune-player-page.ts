import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Track } from '@data/models/catalog.models';
import { PlaybackTarget } from '@data/models/player.models';
import { NowPlayingService } from '@data/services/now-playing.service';
import { PlayerService } from '@data/services/player.service';
import { SidebarTrackRow } from '@shared/ui/sidebar-track-row/sidebar-track-row';

/**
 * YouTune's player page: the cover large on the left, "Up next" on the right, over the content
 * (the guide and the player bar stay). Lyrics and Related need features the API doesn't have
 * yet, so only Up next is shown (see the ui-skins project doc).
 */
@Component({
  selector: 'app-youtune-player-page',
  imports: [RouterLink, SidebarTrackRow],
  templateUrl: './youtune-player-page.html',
  styleUrl: './youtune-player-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'region', 'aria-label': 'Player page' },
})
export class YoutunePlayerPage {
  protected readonly player = inject(PlayerService);
  protected readonly nowPlaying = inject(NowPlayingService);

  constructor() {
    inject(DestroyRef).onDestroy(this.nowPlaying.openQueueView());
  }

  /** A queued song plays the same album/playlist from that song. */
  protected rowTarget(track: Track): PlaybackTarget | null {
    const context = this.player.context();
    return context ? { ...context, trackId: track.id } : null;
  }
}
