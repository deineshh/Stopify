import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IconName } from '@fortawesome/fontawesome-svg-core';
import { AuthStore } from '@core/auth/auth.store';
import { canUploadMusic } from '@core/auth/auth.guards';
import { LayoutStore } from '@core/layout/layout.store';
import { LibraryService } from '@data/services/library.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';

interface GuideItem {
  label: string;
  icon: IconName;
  link: string;
  exact: boolean;
}

/**
 * YouTune's left guide: Home, Explore and Library, then the user's playlists. The menu button
 * in the top bar shrinks it to an icon rail (LayoutStore's library collapse, so narrow
 * screens start collapsed like Stopify's library).
 */
@Component({
  selector: 'app-youtune-guide',
  imports: [RouterLink, RouterLinkActive, FaIconComponent],
  templateUrl: './youtune-guide.html',
  styleUrl: './youtune-guide.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'navigation', 'aria-label': 'Main', '[class.collapsed]': 'layout.libraryCollapsed()' },
})
export class YoutuneGuide {
  protected readonly auth = inject(AuthStore);
  protected readonly layout = inject(LayoutStore);
  private readonly library = inject(LibraryService);
  private readonly editor = inject(PlaylistEditor);

  protected readonly items: readonly GuideItem[] = [
    { label: 'Home', icon: 'house', link: '/', exact: true },
    { label: 'Explore', icon: 'compass', link: '/search', exact: false },
    { label: 'Library', icon: 'bookmark', link: '/collection', exact: false },
  ];

  protected readonly canUpload = computed(() => canUploadMusic(this.auth.user()));
  protected readonly playlists = computed(() => this.library.items().filter((item) => item.kind === 'playlist'));

  protected createPlaylist(): void {
    this.editor.create().subscribe();
  }
}
