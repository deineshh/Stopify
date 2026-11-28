import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CdkMenuTrigger } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { ToastService } from '@core/notifications/toast.service';
import { PlaybackTarget } from '@data/models/player.models';
import { Track } from '@data/models/catalog.models';
import { LikedSongs } from '@data/services/liked-songs.service';
import { NowPlayingService } from '@data/services/now-playing.service';
import { PlayerService } from '@data/services/player.service';
import { SidebarTrackRow } from '@shared/ui/sidebar-track-row/sidebar-track-row';
import { TrackMenu } from '@shared/ui/menus/track-menu';

/** Right sidebar "Now Playing" view: artwork, artist spotlight, credits and what's next. */
@Component({
  selector: 'app-now-playing-panel',
  imports: [RouterLink, CdkMenuTrigger, FaIconComponent, SidebarTrackRow, TrackMenu],
  templateUrl: './now-playing-panel.html',
  styleUrl: './now-playing-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'now-playing-view__main-group' },
})
export class NowPlayingPanel {
  protected readonly layout = inject(LayoutStore);
  protected readonly player = inject(PlayerService);
  protected readonly likedSongs = inject(LikedSongs);
  protected readonly nowPlaying = inject(NowPlayingService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  /** Credits fall back to "Main Artist" for every artist when the roles aren't known. */
  protected readonly credits = computed(() => {
    const track = this.player.track();
    return track?.credits ?? track?.artists.map((artist) => ({ artist, role: 'Main Artist' as const })) ?? [];
  });

  /** UI only: the API has no follows yet. */
  private readonly following = signal<ReadonlySet<string>>(new Set());

  protected isFollowing(artistId: string): boolean {
    return this.following().has(artistId);
  }

  protected toggleFollow(artistId: string): void {
    this.following.update((ids) => {
      const next = new Set(ids);
      if (!next.delete(artistId)) {
        next.add(artistId);
      }
      return next;
    });
  }

  /** There are no song pages, so the link is the song's album. */
  protected copyLink(track: Track): void {
    if (!track.album.id) {
      return;
    }
    const url = new URL(this.router.serializeUrl(this.router.createUrlTree(['/album', track.album.id])), location.origin).href;
    const failed = () => this.toast.show("Couldn't copy the link");
    if (!navigator.clipboard) {
      failed(); // Only on https or localhost.
      return;
    }
    navigator.clipboard.writeText(url).then(() => this.toast.show('Link copied to clipboard'), failed);
  }

  /** Queue rows play the same album/playlist from that song. */
  protected rowTarget(track: Track): PlaybackTarget | null {
    const context = this.player.context();
    return context ? { ...context, trackId: track.id } : null;
  }
}
