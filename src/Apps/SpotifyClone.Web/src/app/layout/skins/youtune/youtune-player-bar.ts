import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LikedSongs } from '@data/services/liked-songs.service';
import { PlayerService } from '@data/services/player.service';
import { RangeSlider } from '@shared/ui/range-slider/range-slider';
import { DurationPipe } from '@shared/pipes/duration.pipe';
import { DevicePicker } from '../../device-picker/device-picker';

/**
 * YouTune's player bar: a full-width bar with the progress line along its top edge, the
 * controls on the left, the song in the middle and the options on the right. The cover or the
 * arrow opens the player page.
 */
@Component({
  selector: 'app-youtune-player-bar',
  imports: [RouterLink, FaIconComponent, RangeSlider, DurationPipe, DevicePicker],
  templateUrl: './youtune-player-bar.html',
  styleUrl: './youtune-player-bar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'region', 'aria-label': 'Player', '[class.empty]': '!player.track()' },
})
export class YoutunePlayerBar {
  protected readonly player = inject(PlayerService);
  protected readonly likedSongs = inject(LikedSongs);

  /** The player page is open. */
  readonly expanded = input(false);
  readonly toggleExpanded = output<void>();

  protected readonly volumeIcon = computed(() => {
    const volume = this.player.effectiveVolume();
    return volume === 0 ? 'volume-xmark' : volume < 50 ? 'volume-low' : 'volume-high';
  });

  protected readonly repeatTitle = computed(() => {
    switch (this.player.repeat()) {
      case 'off':
        return 'Repeat all';
      case 'all':
        return 'Repeat one';
      default:
        return 'Repeat off';
    }
  });
}
