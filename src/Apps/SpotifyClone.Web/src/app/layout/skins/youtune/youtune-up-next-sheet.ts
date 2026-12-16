import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { YoutuneUpNext } from './youtune-up-next';

/**
 * The bottom of YouTune's phone player: YouTube Music's tab strip. "Up next" slides the queue
 * up as a sheet over the player; tapping the tab again (or Escape) lowers it. Lyrics and
 * Related need features the API doesn't have yet, so they're not shown.
 */
@Component({
  selector: 'app-youtune-up-next-sheet',
  imports: [YoutuneUpNext],
  template: `
    <div class="yt-sheet__tabs" role="tablist">
      <button
        class="yt-sheet__tab"
        role="tab"
        type="button"
        id="yt-sheet-tab"
        aria-controls="yt-sheet-panel"
        [attr.aria-selected]="open()"
        [attr.aria-expanded]="open()"
        (click)="open.set(!open())"
      >
        Up next
      </button>
    </div>
    @if (open()) {
      <div class="yt-sheet__panel" role="tabpanel" id="yt-sheet-panel" aria-labelledby="yt-sheet-tab">
        <app-youtune-up-next class="yt-sheet__list" />
      </div>
    }
  `,
  styleUrl: './youtune-up-next-sheet.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.open]': 'open()',
    '(keydown.escape)': 'close($event)',
  },
})
export class YoutuneUpNextSheet {
  protected readonly open = signal(false);

  /** Escape lowers the sheet first; the player closes on the next one. */
  protected close(event: Event): void {
    if (this.open()) {
      event.stopPropagation();
      this.open.set(false);
    }
  }
}
