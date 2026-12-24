import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { LyricsService } from '@data/services/lyrics.service';
import { PlayerService } from '@data/services/player.service';
import { LyricsView } from '@shared/ui/lyrics-view/lyrics-view';
import { YoutuneRelated } from './youtune-related';
import { YoutuneTab } from './youtune-tab';
import { YoutuneUpNext } from './youtune-up-next';

/**
 * The bottom of YouTune's phone player: YouTube Music's tab strip. A tab slides the queue, the
 * lyrics or related songs up as a sheet over the player; tapping it again (or Escape) lowers
 * the sheet.
 */
@Component({
  selector: 'app-youtune-up-next-sheet',
  imports: [LyricsView, YoutuneRelated, YoutuneUpNext],
  template: `
    <div class="yt-sheet__tabs" role="tablist">
      <button
        class="yt-sheet__tab"
        role="tab"
        type="button"
        id="yt-sheet-up-next-tab"
        aria-controls="yt-sheet-panel"
        [attr.aria-selected]="tab() === 'up-next'"
        [attr.aria-expanded]="tab() === 'up-next'"
        (click)="toggle('up-next')"
      >
        Up next
      </button>
      <button
        class="yt-sheet__tab"
        role="tab"
        type="button"
        id="yt-sheet-lyrics-tab"
        aria-controls="yt-sheet-panel"
        [attr.aria-selected]="tab() === 'lyrics'"
        [attr.aria-expanded]="tab() === 'lyrics'"
        [disabled]="!lyrics.available() && tab() !== 'lyrics'"
        (click)="toggle('lyrics')"
      >
        Lyrics
      </button>
      <button
        class="yt-sheet__tab"
        role="tab"
        type="button"
        id="yt-sheet-related-tab"
        aria-controls="yt-sheet-panel"
        [attr.aria-selected]="tab() === 'related'"
        [attr.aria-expanded]="tab() === 'related'"
        [disabled]="!player.track()"
        (click)="toggle('related')"
      >
        Related
      </button>
    </div>
    @if (tab(); as open) {
      <div class="yt-sheet__panel" role="tabpanel" id="yt-sheet-panel" [attr.aria-labelledby]="'yt-sheet-' + open + '-tab'">
        @switch (open) {
          @case ('up-next') {
            <app-youtune-up-next class="yt-sheet__list" />
          }
          @case ('lyrics') {
            <app-lyrics-view class="yt-sheet__lyrics" />
          }
          @case ('related') {
            <app-youtune-related class="yt-sheet__list" />
          }
        }
      </div>
    }
  `,
  styleUrl: './youtune-up-next-sheet.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.open]': '!!tab()',
    '(keydown.escape)': 'close($event)',
  },
})
export class YoutuneUpNextSheet {
  protected readonly player = inject(PlayerService);
  protected readonly lyrics = inject(LyricsService);

  /** What the sheet shows; `null` while it's down. */
  protected readonly tab = signal<YoutuneTab | null>(null);

  protected toggle(tab: YoutuneTab): void {
    this.tab.update((open) => (open === tab ? null : tab));
  }

  /** Escape lowers the sheet first; the player closes on the next one. */
  protected close(event: Event): void {
    if (this.tab()) {
      event.stopPropagation();
      this.tab.set(null);
    }
  }
}
