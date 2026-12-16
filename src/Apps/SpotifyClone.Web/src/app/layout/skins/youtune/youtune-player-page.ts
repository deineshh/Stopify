import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { PlayerService } from '@data/services/player.service';
import { YoutuneUpNext } from './youtune-up-next';

/**
 * YouTune's player page: the cover large on the left, "Up next" on the right, over the content
 * (the guide and the player bar stay). Lyrics and Related need features the API doesn't have
 * yet, so only Up next is shown (see the ui-skins project doc).
 */
@Component({
  selector: 'app-youtune-player-page',
  imports: [YoutuneUpNext],
  templateUrl: './youtune-player-page.html',
  styleUrl: './youtune-player-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'region', 'aria-label': 'Player page' },
})
export class YoutunePlayerPage {
  protected readonly player = inject(PlayerService);
}
