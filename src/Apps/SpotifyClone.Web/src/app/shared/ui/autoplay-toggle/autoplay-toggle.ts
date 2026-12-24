import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { PlayerService } from '@data/services/player.service';

/** The Autoplay switch at the end of a queue. */
@Component({
  selector: 'app-autoplay-toggle',
  template: `
    <button
      class="autoplay-toggle"
      type="button"
      role="switch"
      [attr.aria-checked]="player.autoplay()"
      (click)="player.toggleAutoplay()"
    >
      <span class="autoplay-toggle__text">
        <span class="autoplay-toggle__title">Autoplay</span>
        <span class="autoplay-toggle__hint">Similar songs play when your music ends</span>
      </span>
      <span class="switch" aria-hidden="true"></span>
    </button>
  `,
  styleUrl: './autoplay-toggle.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AutoplayToggle {
  protected readonly player = inject(PlayerService);
}
