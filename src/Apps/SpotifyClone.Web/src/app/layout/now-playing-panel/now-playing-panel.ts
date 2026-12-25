import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CdkMenuTrigger } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { LinkSharing } from '@core/share/link-sharing';
import { Track } from '@data/models/catalog.models';
import { FollowedArtists } from '@data/services/followed-artists.service';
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
  protected readonly followedArtists = inject(FollowedArtists);
  protected readonly nowPlaying = inject(NowPlayingService);
  private readonly links = inject(LinkSharing);

  /** Credits fall back to "Main Artist" for every artist when the roles aren't known. */
  protected readonly credits = computed(() => {
    const track = this.player.track();
    return track?.credits ?? track?.artists.map((artist) => ({ artist, role: 'Main Artist' as const })) ?? [];
  });

  /** There are no song pages, so the link is the song's album. */
  protected copyLink(track: Track): void {
    if (track.album.id) {
      this.links.copy(['/album', track.album.id]);
    }
  }
}
