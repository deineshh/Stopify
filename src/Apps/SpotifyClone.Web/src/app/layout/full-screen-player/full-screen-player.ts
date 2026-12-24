import {
  ChangeDetectionStrategy,
  Component,
  DOCUMENT,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { CdkTrapFocus } from '@angular/cdk/a11y';
import { CdkMenuTrigger } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { ViewportService } from '@core/layout/viewport.service';
import { LikedSongs } from '@data/services/liked-songs.service';
import { LyricsService } from '@data/services/lyrics.service';
import { NowPlayingService } from '@data/services/now-playing.service';
import { PlayerService } from '@data/services/player.service';
import { ArtistNamesPipe } from '@shared/pipes/artist-names.pipe';
import { DurationPipe } from '@shared/pipes/duration.pipe';
import { LyricsView } from '@shared/ui/lyrics-view/lyrics-view';
import { TrackMenu } from '@shared/ui/menus/track-menu';
import { RangeSlider } from '@shared/ui/range-slider/range-slider';
import { DevicePicker } from '../device-picker/device-picker';
import { QueueList } from '../queue-list/queue-list';

/**
 * The player over the whole screen. On desktop it's Spotify's "Full screen" (it also asks the
 * browser for full screen, and leaving that closes it); on phones it's the expanded player that
 * opens from the mini player.
 */
@Component({
  selector: 'app-full-screen-player',
  imports: [
    RouterLink,
    CdkTrapFocus,
    CdkMenuTrigger,
    FaIconComponent,
    RangeSlider,
    DurationPipe,
    ArtistNamesPipe,
    LyricsView,
    QueueList,
    TrackMenu,
    DevicePicker,
  ],
  templateUrl: './full-screen-player.html',
  styleUrl: './full-screen-player.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'full-screen-player',
    role: 'region',
    'aria-label': 'Full screen player',
    '(keydown.escape)': 'close()',
  },
})
export class FullScreenPlayer {
  protected readonly player = inject(PlayerService);
  protected readonly likedSongs = inject(LikedSongs);
  private readonly lyrics = inject(LyricsService);
  protected readonly nowPlaying = inject(NowPlayingService);
  protected readonly viewport = inject(ViewportService);
  private readonly layout = inject(LayoutStore);
  private readonly document = inject(DOCUMENT);

  private readonly closeButton = viewChild.required<ElementRef<HTMLButtonElement>>('closeButton');

  /** Where focus goes back to when it closes. */
  private readonly opener = this.document.activeElement as HTMLElement | null;
  /** Whether this view put the page in browser full screen (and so should take it out again). */
  private requestedFullscreen = false;

  /** What's where the cover was. */
  private readonly panel = signal<'lyrics' | 'queue' | null>(null);
  protected readonly lyricsOpen = computed(() => this.panel() === 'lyrics');
  /** Phones only: on larger screens the queue is next to the page, and this view is all about the cover. */
  protected readonly queueOpen = computed(() => this.panel() === 'queue' && this.viewport.isMobile());
  /** Dimmed for a song without lyrics; open ones can always be closed. */
  protected readonly lyricsDisabled = computed(() => !this.lyrics.available() && !this.lyricsOpen());

  protected readonly closeLabel = computed(() => (this.viewport.isMobile() ? 'Close' : 'Exit full screen'));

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

  constructor() {
    const document = this.document;
    const onFullscreenChange = () => {
      if (this.requestedFullscreen && !document.fullscreenElement) {
        // Esc / F11 left the browser's full screen: leave this view too.
        this.requestedFullscreen = false;
        this.layout.closeFullScreenPlayer();
      }
    };
    document.addEventListener('fullscreenchange', onFullscreenChange);

    afterNextRender(() => {
      this.closeButton().nativeElement.focus();
      if (!this.viewport.isMobile() && !document.fullscreenElement && document.documentElement.requestFullscreen) {
        document.documentElement
          .requestFullscreen()
          .then(() => (this.requestedFullscreen = true))
          .catch(() => undefined); // Not allowed (e.g. not from a click): the view still covers the window.
      }
    });

    inject(DestroyRef).onDestroy(() => {
      document.removeEventListener('fullscreenchange', onFullscreenChange);
      if (this.requestedFullscreen && document.fullscreenElement) {
        this.requestedFullscreen = false;
        document.exitFullscreen().catch(() => undefined);
      }
      this.opener?.focus?.();
    });
  }

  protected toggleLyrics(): void {
    if (!this.lyricsDisabled()) {
      this.panel.set(this.lyricsOpen() ? null : 'lyrics');
    }
  }

  protected toggleQueue(): void {
    this.panel.set(this.queueOpen() ? null : 'queue');
  }

  protected close(): void {
    this.layout.closeFullScreenPlayer();
  }

  /** A link in the view goes to its page, which is under this view. */
  protected navigated(): void {
    this.close();
  }
}
