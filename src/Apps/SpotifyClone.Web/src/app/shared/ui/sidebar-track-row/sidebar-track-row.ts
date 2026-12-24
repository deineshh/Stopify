import { ChangeDetectionStrategy, Component, booleanAttribute, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CdkMenuTrigger } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { Track } from '@data/models/catalog.models';
import { PlaybackTarget } from '@data/models/player.models';
import { PlayerService } from '@data/services/player.service';
import { RowTapDirective } from '../../directives/row-tap.directive';
import { ArtistNamesPipe } from '../../pipes/artist-names.pipe';
import { TrackMenu } from '../menus/track-menu';

/**
 * Compact track row used in the right sidebar ("Next in queue", queue list) and in YouTune's
 * player tabs. Its "…" button opens the menu it's given; place one per list.
 */
@Component({
  selector: 'app-sidebar-track-row',
  imports: [RouterLink, CdkMenuTrigger, FaIconComponent, ArtistNamesPipe],
  hostDirectives: [RowTapDirective],
  templateUrl: './sidebar-track-row.html',
  styleUrl: './sidebar-track-row.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'right-sidebar__track-item',
    '[class.current]': 'current()',
    '(dblclick)': 'play()',
  },
})
export class SidebarTrackRow {
  private readonly player = inject(PlayerService);

  readonly track = input.required<Track>();
  readonly menu = input.required<TrackMenu>();
  /** It's in the queue: playing it skips the songs before it. */
  readonly queued = input(false, { transform: booleanAttribute });
  /** What the row plays when it isn't in the queue; without one there's nothing to play. */
  readonly target = input<PlaybackTarget | null>(null);
  /** Marks the playing song (green title, pause button). */
  readonly current = input(false);

  protected readonly playing = computed(() => this.current() && this.player.isPlaying());

  constructor() {
    inject(RowTapDirective).appRowTap.subscribe(() => this.play());
  }

  protected toggle(): void {
    if (this.current()) {
      this.player.togglePlay();
    } else {
      this.play();
    }
  }

  protected play(): void {
    const target = this.target();
    if (this.current()) {
      this.player.resume();
    } else if (this.queued()) {
      this.player.skipTo(this.track());
    } else if (target) {
      this.player.playOrResume(target);
    }
  }
}
