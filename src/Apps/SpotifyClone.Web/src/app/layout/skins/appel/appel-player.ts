import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { LikedSongs } from '@data/services/liked-songs.service';
import { LyricsService } from '@data/services/lyrics.service';
import { PlayerService } from '@data/services/player.service';
import { RangeSlider } from '@shared/ui/range-slider/range-slider';
import { DurationPipe } from '@shared/pipes/duration.pipe';
import { DevicePicker } from '../../device-picker/device-picker';

/**
 * Appel's player (Apple Music style): a floating glass pill with the controls on the left, a
 * "display" in the middle (cover, song, progress line) and lyrics / queue / volume on the right.
 */
@Component({
  selector: 'app-appel-player',
  imports: [RouterLink, FaIconComponent, RangeSlider, DurationPipe, DevicePicker],
  templateUrl: './appel-player.html',
  styleUrl: './appel-player.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'region', 'aria-label': 'Player' },
})
export class AppelPlayer {
  protected readonly player = inject(PlayerService);
  protected readonly likedSongs = inject(LikedSongs);
  protected readonly layout = inject(LayoutStore);
  private readonly lyrics = inject(LyricsService);

  protected readonly queueOpen = computed(() => this.layout.rightPanel() === 'queue');
  protected readonly lyricsOpen = computed(() => this.layout.rightPanel() === 'lyrics');
  /** Off for a song without lyrics; an open panel can always be closed. */
  protected readonly lyricsDisabled = computed(() => !this.lyrics.available() && !this.lyricsOpen());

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
