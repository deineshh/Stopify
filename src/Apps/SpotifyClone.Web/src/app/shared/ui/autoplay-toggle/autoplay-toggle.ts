import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { PlayerService } from '@data/services/player.service';
import { SwitchRow } from '../switch-row/switch-row';

/** The Autoplay switch at the end of a queue. */
@Component({
  selector: 'app-autoplay-toggle',
  imports: [SwitchRow],
  template: `
    <app-switch-row
      label="Autoplay"
      hint="Similar songs play when your music ends"
      [checked]="player.autoplay()"
      (toggled)="player.toggleAutoplay()"
    />
  `,
  styles: `
    :host {
      display: block;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AutoplayToggle {
  protected readonly player = inject(PlayerService);
}
