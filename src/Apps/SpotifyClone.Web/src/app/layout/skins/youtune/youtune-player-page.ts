import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { LyricsService } from '@data/services/lyrics.service';
import { PlayerService } from '@data/services/player.service';
import { LyricsView } from '@shared/ui/lyrics-view/lyrics-view';
import { YoutuneUpNext } from './youtune-up-next';

/**
 * YouTune's player page: the cover large on the left, "Up next" and "Lyrics" on the right, over
 * the content (the guide and the player bar stay). Related needs a feature the API doesn't have
 * yet, so it's not shown (see the ui-skins project doc).
 */
@Component({
  selector: 'app-youtune-player-page',
  imports: [LyricsView, YoutuneUpNext],
  templateUrl: './youtune-player-page.html',
  styleUrl: './youtune-player-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'region', 'aria-label': 'Player page' },
})
export class YoutunePlayerPage {
  protected readonly player = inject(PlayerService);
  protected readonly lyrics = inject(LyricsService);

  protected readonly tab = signal<'up-next' | 'lyrics'>('up-next');
}
