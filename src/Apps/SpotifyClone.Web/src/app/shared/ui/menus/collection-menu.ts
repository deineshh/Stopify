import { ChangeDetectionStrategy, Component, Signal, TemplateRef, computed, inject, viewChild } from '@angular/core';
import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { Router } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { AuthStore } from '@core/auth/auth.store';
import { LinkSharing } from '@core/share/link-sharing';
import { CollectionRef } from '@data/models/collection.models';
import { DownloadRef } from '@data/models/download.models';
import { LibraryItem } from '@data/models/library.models';
import { PlaylistRef } from '@data/models/playlist.models';
import { FollowedArtists } from '@data/services/followed-artists.service';
import { LibraryService } from '@data/services/library.service';
import { PlayerService } from '@data/services/player.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { SavedAlbums } from '@data/services/saved-albums.service';
import { SavedPlaylists } from '@data/services/saved-playlists.service';
import { PlaylistDialogs } from '../dialogs/playlist-dialogs';
import { DownloadActions } from '../downloads/download-actions';
import { PlaylistPicker } from './playlist-picker';
import { SubmenuTrigger } from './submenu-trigger';

/**
 * The menu for an album, an artist, a playlist or a mix: the "…" of its page, a right-click on
 * its card or its row in Your Library. One per view; pass a signal of what it's about as trigger
 * data: `[cdkMenuTriggerData]="{ $implicit: ref }"`.
 *
 * A signal, not the value: a CDK menu trigger keeps the data it was first opened with, so a
 * plain value would still show the old name or visibility after a playlist changed.
 */
@Component({
  selector: 'app-collection-menu',
  imports: [CdkMenu, CdkMenuItem, CdkMenuTrigger, SubmenuTrigger, FaIconComponent, PlaylistPicker],
  templateUrl: './collection-menu.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CollectionMenu {
  protected readonly auth = inject(AuthStore);
  private readonly appearance = inject(AppearanceStore);
  private readonly router = inject(Router);
  private readonly links = inject(LinkSharing);
  private readonly player = inject(PlayerService);
  private readonly library = inject(LibraryService);
  private readonly savedAlbums = inject(SavedAlbums);
  private readonly savedPlaylists = inject(SavedPlaylists);
  private readonly followedArtists = inject(FollowedArtists);
  private readonly editor = inject(PlaylistEditor);
  protected readonly dialogs = inject(PlaylistDialogs);
  protected readonly downloads = inject(DownloadActions);

  readonly template = viewChild.required<TemplateRef<{ $implicit: Signal<CollectionRef | null> }>>('menu');

  protected readonly radioLabel = computed(() => this.appearance.skin().radioLabel ?? 'Go to radio');

  /** "Save to Your Library" or "Follow", or the opposite; null for the user's own playlists and mixes. */
  protected libraryAction({ kind, id, own }: CollectionRef): { label: string; added: boolean } | null {
    const added = this.entriesOf(kind)?.has(id);
    if (added === undefined || own || this.canEditSongs(id)) {
      return null;
    }
    if (kind === 'artist') {
      const follow = this.appearance.skin().followLabels?.follow ?? 'Follow';
      return { label: added ? `Un${follow.toLowerCase()}` : follow, added };
    }
    return { label: added ? 'Remove from Your Library' : 'Save to Your Library', added };
  }

  protected toggleInLibrary({ kind, id }: CollectionRef): void {
    this.entriesOf(kind)?.toggle({ id });
  }

  /** The playlist's details, if the user may change them. */
  protected ownPlaylist({ kind, id, own }: CollectionRef): PlaylistRef | null {
    if (own) {
      return own;
    }
    const item = kind === 'playlist' ? this.findInLibrary(id) : undefined;
    return item?.owned && !item.likedSongs ? toPlaylistRef(item) : null;
  }

  /** Nobody else can open a link to Liked Songs or a mix. */
  protected canShare({ kind, id }: CollectionRef): boolean {
    return kind !== 'mix' && !this.findInLibrary(id)?.likedSongs;
  }

  protected downloadOf({ kind, id }: CollectionRef): DownloadRef | null {
    return kind === 'album' || kind === 'playlist' ? { kind, id } : null;
  }

  protected addToQueue(ref: CollectionRef): void {
    this.player.addAllToQueue(ref);
  }

  protected startRadio(ref: CollectionRef): void {
    this.player.startRadioOf(ref);
  }

  protected togglePublic(playlist: PlaylistRef): void {
    this.editor.setPublic(playlist, !playlist.isPublic).subscribe();
  }

  protected copyLink({ kind, id }: CollectionRef): void {
    this.links.copy([`/${kind}`, id]);
  }

  protected open(link: readonly string[]): void {
    void this.router.navigate(link);
  }

  protected logIn(): void {
    void this.router.navigate(['/login'], { queryParams: { redirect: this.router.url } });
  }

  private entriesOf(kind: CollectionRef['kind']) {
    switch (kind) {
      case 'album':
        return this.savedAlbums;
      case 'artist':
        return this.followedArtists;
      case 'playlist':
        return this.savedPlaylists;
      case 'mix':
        return undefined;
    }
  }

  /** Playlists the user made or collaborates on are in their library anyway. */
  private canEditSongs(id: string): boolean {
    const item = this.findInLibrary(id);
    return !!item && (!!item.owned || !!item.collaborative);
  }

  private findInLibrary(id: string): LibraryItem | undefined {
    return this.library.items().find((item) => item.id === id);
  }
}

function toPlaylistRef(item: LibraryItem): PlaylistRef {
  return {
    id: item.id,
    name: item.title,
    description: item.description ?? null,
    isPublic: !!item.isPublic,
    cover: item.cover,
    hasCustomCover: !!item.hasCustomCover,
  };
}
