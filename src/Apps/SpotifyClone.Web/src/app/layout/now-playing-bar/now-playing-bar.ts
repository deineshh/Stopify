import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Location } from '@angular/common';
import { Router, RouterLink, isActive } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { ViewportService } from '@core/layout/viewport.service';
import { LikedSongs } from '@data/services/liked-songs.service';
import { LyricsService } from '@data/services/lyrics.service';
import { PlayerService } from '@data/services/player.service';
import { RangeSlider } from '@shared/ui/range-slider/range-slider';
import { DurationPipe } from '@shared/pipes/duration.pipe';
import { ArtistNamesPipe } from '@shared/pipes/artist-names.pipe';
import { DevicePicker } from '../device-picker/device-picker';
import { Miniplayer } from '../miniplayer/miniplayer';

/**
 * Bottom player bar. On phones the same component renders as the compact
 * mini player that floats above the tab bar.
 */
@Component({
  selector: 'app-now-playing-bar',
  imports: [RouterLink, FaIconComponent, RangeSlider, DurationPipe, ArtistNamesPipe, DevicePicker],
  templateUrl: './now-playing-bar.html',
  styleUrl: './now-playing-bar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'now-playing-bar layout-section',
    '[class.empty]': '!player.track()',
    role: 'region',
    'aria-label': 'Player',
  },
})
export class NowPlayingBar {
  protected readonly layout = inject(LayoutStore);
  protected readonly player = inject(PlayerService);
  protected readonly likedSongs = inject(LikedSongs);
  private readonly lyrics = inject(LyricsService);
  protected readonly viewport = inject(ViewportService);
  protected readonly miniplayer = inject(Miniplayer);
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  protected readonly volumeIcon = computed(() => {
    const volume = this.player.effectiveVolume();
    return volume === 0 ? 'volume-xmark' : volume < 34 ? 'volume-off' : volume < 67 ? 'volume-low' : 'volume-high';
  });

  protected readonly nowPlayingViewOpen = computed(() => this.layout.rightPanel() === 'now-playing');
  protected readonly nowPlayingViewTitle = computed(() =>
    this.viewport.isMobile() ? 'Open the player' : this.nowPlayingViewOpen() ? 'Hide Now Playing view' : 'Show Now Playing view',
  );

  /** The cover: the Now Playing view on desktop, the expanded player on phones (there's no sidebar). */
  protected openNowPlaying(): void {
    if (this.viewport.isMobile()) {
      this.layout.openFullScreenPlayer();
    } else {
      this.layout.toggleRightPanel('now-playing');
    }
  }

  protected readonly lyricsOpen = isActive('/lyrics', this.router);
  /** Dimmed for a song without lyrics; a page that's open can always be closed. */
  protected readonly lyricsDisabled = computed(() => !this.lyrics.available() && !this.lyricsOpen());
  private openedLyrics = false;

  /** Opens the lyrics page, or goes back to the page it was opened from. */
  protected toggleLyrics(): void {
    if (this.lyricsDisabled()) {
      return;
    }
    if (!this.lyricsOpen()) {
      this.openedLyrics = true;
      void this.router.navigateByUrl('/lyrics');
    } else if (this.openedLyrics) {
      this.location.back();
    } else {
      void this.router.navigateByUrl('/');
    }
  }

  /** The title says what a click does; the label says what's on now (the button cycles three states). */
  protected readonly repeatLabel = computed(() => {
    switch (this.player.repeat()) {
      case 'off':
        return 'Repeat: off';
      case 'all':
        return 'Repeat: all';
      default:
        return 'Repeat: one song';
    }
  });

  protected readonly repeatTitle = computed(() => {
    switch (this.player.repeat()) {
      case 'off':
        return 'Enable repeat';
      case 'all':
        return 'Enable repeat one';
      default:
        return 'Disable repeat';
    }
  });
}
