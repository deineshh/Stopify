import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  Signal,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { CdkContextMenuTrigger, CdkMenu, CdkMenuItem, CdkMenuItemRadio, CdkMenuTrigger } from '@angular/cdk/menu';
import { ConnectedPosition } from '@angular/cdk/overlay';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AuthStore } from '@core/auth/auth.store';
import { canUploadMusic } from '@core/auth/auth.guards';
import { LayoutStore } from '@core/layout/layout.store';
import { LIBRARY_FILTERS, LIBRARY_SORTS, LibraryItem } from '@data/models/library.models';
import { PlaybackTarget } from '@data/models/player.models';
import { PlaylistRef } from '@data/models/playlist.models';
import { FollowedArtists } from '@data/services/followed-artists.service';
import { LibraryService } from '@data/services/library.service';
import { PlayerService } from '@data/services/player.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { SavedAlbums } from '@data/services/saved-albums.service';
import { SavedPlaylists } from '@data/services/saved-playlists.service';
import { PlaylistMenu } from '@shared/ui/menus/playlist-menu';

/** "Your Library" panel (left sidebar on desktop, the Library tab on phones). */
@Component({
  selector: 'app-library-sidebar',
  imports: [
    RouterLink,
    RouterLinkActive,
    FaIconComponent,
    CdkContextMenuTrigger,
    CdkMenu,
    CdkMenuItem,
    CdkMenuItemRadio,
    CdkMenuTrigger,
    PlaylistMenu,
  ],
  templateUrl: './library-sidebar.html',
  styleUrl: './library-sidebar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'left-sidebar__main-group sidebar-main',
    role: 'navigation',
    'aria-label': 'Your Library',
  },
})
export class LibrarySidebar {
  protected readonly layout = inject(LayoutStore);
  protected readonly library = inject(LibraryService);
  protected readonly auth = inject(AuthStore);
  protected readonly player = inject(PlayerService);
  private readonly editor = inject(PlaylistEditor);
  private readonly followedArtists = inject(FollowedArtists);
  private readonly savedAlbums = inject(SavedAlbums);
  private readonly savedPlaylists = inject(SavedPlaylists);

  protected readonly filters = LIBRARY_FILTERS;
  protected readonly sorts = LIBRARY_SORTS;
  protected readonly sortLabel = computed(() => LIBRARY_SORTS.find((sort) => sort.id === this.library.sort())?.label);

  /** Creators and admins also get "Upload music" in the Create menu. */
  protected readonly canUpload = computed(() => canUploadMusic(this.auth.user()));
  /** The Create menu opens below its button, left-aligned (right-aligned when there's no room). */
  protected readonly createMenuPosition: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
    { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 4 },
  ];
  /** The Sort menu's button is at the right edge, so it opens the other way around. */
  protected readonly sortMenuPosition = [...this.createMenuPosition].reverse();

  protected readonly searchOpen = signal(false);
  /** The row whose menu is open stays highlighted. */
  protected readonly menuItemId = signal<string | null>(null);

  protected kindLabel(item: LibraryItem): string {
    switch (item.kind) {
      case 'playlist':
        return 'Playlist';
      case 'artist':
        return 'Artist';
      case 'album':
        return item.albumType ?? 'Album';
    }
  }

  protected target(item: LibraryItem): PlaybackTarget {
    return { kind: item.kind, id: item.id };
  }

  /** Unfollows the artist or removes the saved album or playlist (the menu of their rows). */
  protected remove(item: LibraryItem): void {
    const entries = { artist: this.followedArtists, album: this.savedAlbums, playlist: this.savedPlaylists };
    entries[item.kind].toggle(item);
  }

  /** Creates "My Playlist #N" and opens it (guests are sent to log in). The empty-library card calls this directly. */
  protected createPlaylist(): void {
    this.editor.create().subscribe();
  }

  protected menuClosed(itemId: string): void {
    if (this.menuItemId() === itemId) {
      this.menuItemId.set(null);
    }
  }

  private readonly refs = new Map<string, Signal<PlaylistRef | null>>();

  /**
   * What the playlist menu (right-click on one of your playlists) acts on: the row's playlist as
   * it is now (see PlaylistMenu for why it's a signal). One stable signal per playlist.
   */
  protected refFor(id: string): Signal<PlaylistRef | null> {
    let ref = this.refs.get(id);
    if (!ref) {
      ref = computed(() => {
        const item = this.library.items().find((candidate) => candidate.id === id);
        return item ? toRef(item) : null;
      });
      this.refs.set(id, ref);
    }
    return ref;
  }
  private readonly injector = inject(Injector);
  private readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');

  protected openSearch(): void {
    this.searchOpen.set(true);
    // The field only exists after the next render.
    afterNextRender(() => this.searchInput()?.nativeElement.focus(), { injector: this.injector });
  }

  protected closeSearchIfEmpty(): void {
    if (this.library.query() === '') {
      this.searchOpen.set(false);
    }
  }

  protected clearSearch(): void {
    this.library.query.set('');
    this.searchInput()?.nativeElement.focus();
  }
}

function toRef(item: LibraryItem): PlaylistRef {
  return {
    id: item.id,
    name: item.title,
    description: item.description ?? null,
    isPublic: !!item.isPublic,
    cover: item.cover,
    hasCustomCover: !!item.hasCustomCover,
  };
}
