import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { LyricsService } from '@data/services/lyrics.service';
import { PlayerService } from '@data/services/player.service';
import { LyricsView } from '@shared/ui/lyrics-view/lyrics-view';
import { YoutuneRelated } from './youtune-related';
import { YoutuneTab } from './youtune-tab';
import { YoutuneUpNext } from './youtune-up-next';

/**
 * YouTune's player page: the cover large on the left, "Up next", "Lyrics" and "Related" on the
 * right, over the content (the guide and the player bar stay).
 */
@Component({
  selector: 'app-youtune-player-page',
  imports: [LyricsView, YoutuneRelated, YoutuneUpNext],
  templateUrl: './youtune-player-page.html',
  styleUrl: './youtune-player-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'region', 'aria-label': 'Player page' },
})
export class YoutunePlayerPage {
  protected readonly player = inject(PlayerService);
  protected readonly lyrics = inject(LyricsService);

  protected readonly tab = signal<YoutuneTab>('up-next');
}
