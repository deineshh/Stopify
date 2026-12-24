import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { PlayerService } from '@data/services/player.service';
import { DevicePicker } from '../device-picker/device-picker';

/** Says that the player controls another device, and which one. A click opens the device list. */
@Component({
  selector: 'app-remote-bar',
  imports: [FaIconComponent, DevicePicker],
  template: `
    @if (player.remoteDevice(); as device) {
      <button appDevicePicker class="remote-bar__btn">
        <fa-icon [icon]="['fas', 'volume-high']" />
        <span class="remote-bar__text">Playing on {{ device.name }}</span>
      </button>
    }
  `,
  styleUrl: './remote-bar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'remote-bar', role: 'status' },
})
export class RemoteBar {
  protected readonly player = inject(PlayerService);
}
