import { ChangeDetectionStrategy, Component, TemplateRef, inject, viewChild } from '@angular/core';
import { CdkMenu, CdkMenuItem } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { of, switchMap } from 'rxjs';
import { CollectionRef } from '@data/models/collection.models';
import { PlaylistRef } from '@data/models/playlist.models';
import { CollectionTracks } from '@data/services/collection-tracks.service';
import { LibraryService } from '@data/services/library.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';

/** What goes into the playlist: one song, or all of an album, a playlist or a mix. */
export type PlaylistPickerSongs = { trackId: string } | { collection: CollectionRef };

/** The "Add to playlist" submenu. One per menu; its trigger passes the songs (`{ $implicit: songs }`). */
@Component({
  selector: 'app-playlist-picker',
  imports: [CdkMenu, CdkMenuItem, FaIconComponent],
  template: `
    <ng-template #menu let-songs>
      <div class="menu" cdkMenu aria-label="Add to playlist">
        <button class="menu__item" type="button" cdkMenuItem (cdkMenuItemTriggered)="addToNew(songs)">
          <fa-icon class="menu__icon" [icon]="['fas', 'plus']" />
          <span class="menu__label">New playlist</span>
        </button>
        @let playlists = playlistsFor(songs);
        @if (playlists.length) {
          <hr class="menu__divider" />
        }
        @for (item of playlists; track item.id) {
          <button
            class="menu__item"
            type="button"
            cdkMenuItem
            [cdkMenuitemTypeaheadLabel]="item.title"
            (cdkMenuItemTriggered)="addTo({ id: item.id, name: item.title }, songs)"
          >
            <span class="menu__label">{{ item.title }}</span>
          </button>
        }
      </div>
    </ng-template>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlaylistPicker {
  private readonly library = inject(LibraryService);
  private readonly editor = inject(PlaylistEditor);
  private readonly tracks = inject(CollectionTracks);

  readonly template = viewChild.required<TemplateRef<{ $implicit: PlaylistPickerSongs }>>('menu');

  /** A playlist can't be added to itself. */
  protected playlistsFor(songs: PlaylistPickerSongs) {
    const playlists = this.library.editablePlaylists();
    return 'collection' in songs ? playlists.filter((item) => item.id !== songs.collection.id) : playlists;
  }

  protected addTo(playlist: Pick<PlaylistRef, 'id' | 'name'>, songs: PlaylistPickerSongs): void {
    this.ids(songs)
      .pipe(switchMap((ids) => this.editor.addTracks(playlist, ids)))
      .subscribe();
  }

  protected addToNew(songs: PlaylistPickerSongs): void {
    this.ids(songs)
      .pipe(switchMap((ids) => this.editor.createWith(ids, 'collection' in songs ? songs.collection.name : undefined)))
      .subscribe();
  }

  private ids(songs: PlaylistPickerSongs) {
    return 'collection' in songs ? this.tracks.ids(songs.collection) : of([songs.trackId]);
  }
}
