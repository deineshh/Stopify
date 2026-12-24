import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NowPlayingService } from '@data/services/now-playing.service';
import { PlayerService } from '@data/services/player.service';
import { AutoplayToggle } from '@shared/ui/autoplay-toggle/autoplay-toggle';
import { TrackMenu } from '@shared/ui/menus/track-menu';
import { SidebarTrackRow } from '@shared/ui/sidebar-track-row/sidebar-track-row';

/**
 * The current song and what plays after it, in the queue panel and on the phone player. Loads
 * the queue while it's shown.
 */
@Component({
  selector: 'app-queue-list',
  imports: [RouterLink, AutoplayToggle, SidebarTrackRow, TrackMenu],
  templateUrl: './queue-list.html',
  styleUrl: './queue-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QueueList {
  protected readonly player = inject(PlayerService);
  protected readonly nowPlaying = inject(NowPlayingService);

  constructor() {
    inject(DestroyRef).onDestroy(this.nowPlaying.openQueueView());
  }
}
