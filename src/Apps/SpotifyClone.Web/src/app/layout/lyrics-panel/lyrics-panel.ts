import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { LyricsView } from '@shared/ui/lyrics-view/lyrics-view';

/** Lyrics in the right sidebar: where Appel's player opens them. */
@Component({
  selector: 'app-lyrics-panel',
  imports: [FaIconComponent, LyricsView],
  template: `
    <header class="lyrics-panel__header">
      <h1 class="lyrics-panel__title">Lyrics</h1>
      <button class="lyrics-panel__close-btn" type="button" title="Close" (click)="layout.closeRightPanel()">
        <fa-icon [icon]="['fas', 'xmark']" />
      </button>
    </header>
    <app-lyrics-view class="lyrics-panel__lyrics" />
  `,
  styleUrl: './lyrics-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LyricsPanel {
  protected readonly layout = inject(LayoutStore);
}
