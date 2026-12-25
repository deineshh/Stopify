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
import { Connection } from '@core/connection/connection';
import { LayoutStore } from '@core/layout/layout.store';
import { LIBRARY_FILTERS, LIBRARY_SORTS, LibraryItem } from '@data/models/library.models';
import { PlaybackTarget } from '@data/models/player.models';
import { CollectionRef } from '@data/models/collection.models';
import { DownloadStore } from '@data/services/downloads/download-store';
import { LibraryService } from '@data/services/library.service';
import { PlayerService } from '@data/services/player.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { DownloadActions } from '@shared/ui/downloads/download-actions';
import { CollectionMenu } from '@shared/ui/menus/collection-menu';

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
    CollectionMenu,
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
  protected readonly connection = inject(Connection);
  private readonly editor = inject(PlaylistEditor);
  private readonly downloads = inject(DownloadStore);
  private readonly downloadActions = inject(DownloadActions);

  /** "Downloaded" only once there is something. */
  protected readonly filters = computed(() =>
    LIBRARY_FILTERS.filter((filter) => filter.id !== 'downloaded' || this.downloads.collections().length > 0),
  );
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

  protected isDownloaded({ kind, id }: LibraryItem): boolean {
    return kind !== 'artist' && this.downloadActions.status({ kind, id })?.state === 'done';
  }

  protected target(item: LibraryItem): PlaybackTarget {
    return { kind: item.kind, id: item.id };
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

  private readonly refs = new Map<string, Signal<CollectionRef | null>>();

  /**
   * What the menu of a row is about, as it is now (see CollectionMenu for why it's a signal). One
   * stable signal per row.
   */
  protected refFor(id: string): Signal<CollectionRef | null> {
    let ref = this.refs.get(id);
    if (!ref) {
      ref = computed(() => {
        const item = this.library.items().find((candidate) => candidate.id === id);
        return item ? { kind: item.kind, id: item.id, name: item.title } : null;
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
