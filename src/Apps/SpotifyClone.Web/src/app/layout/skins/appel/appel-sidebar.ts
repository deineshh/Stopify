import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AuthStore } from '@core/auth/auth.store';
import { canUploadMusic } from '@core/auth/auth.guards';
import { SearchQuery } from '@core/layout/search-query';
import { UserMenu } from '@layout/global-header/user-menu/user-menu';
import { LibraryService } from '@data/services/library.service';
import { LikedSongs } from '@data/services/liked-songs.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { AppelLogo } from './appel-logo';

/**
 * Appel's sidebar (Apple Music style): search, Home and Browse, the Library section, the
 * playlists, and the account at the bottom. Radio, New, Recently Added, Artists and Albums
 * need features the API doesn't have yet, so they're left out (see the ui-skins project doc).
 */
@Component({
  selector: 'app-appel-sidebar',
  imports: [RouterLink, RouterLinkActive, FaIconComponent, UserMenu, AppelLogo],
  templateUrl: './appel-sidebar.html',
  styleUrl: './appel-sidebar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'navigation', 'aria-label': 'Main' },
})
export class AppelSidebar {
  protected readonly auth = inject(AuthStore);
  protected readonly search = inject(SearchQuery);
  protected readonly likedSongs = inject(LikedSongs);
  private readonly library = inject(LibraryService);
  private readonly editor = inject(PlaylistEditor);

  protected readonly canUpload = computed(() => canUploadMusic(this.auth.user()));
  protected readonly playlists = computed(() =>
    this.library.items().filter((item) => item.kind === 'playlist' && !item.likedSongs),
  );

  protected createPlaylist(): void {
    this.editor.create().subscribe();
  }
}
