import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IMPORT_TRACK_TITLE_MAX_LENGTH } from '@data/api/ingestion-api';
import { DraftSong, splitNames } from '@data/models/ingestion.models';
import { ImportDraft } from '@data/services/import-draft.service';

/**
 * The songs read from the links, every field editable. The order is the order on their albums.
 * Songs imported before start unticked; the bulk edit applies to every ticked song.
 */
@Component({
  selector: 'app-import-song-table',
  imports: [FaIconComponent, DatePipe],
  templateUrl: './import-song-table.html',
  styleUrl: './import-song-table.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportSongTable {
  protected readonly draft = inject(ImportDraft);
  protected readonly titleMaxLength = IMPORT_TRACK_TITLE_MAX_LENGTH;

  protected readonly bulkArtists = signal('');
  protected readonly bulkAlbum = signal('');
  protected readonly includedCount = computed(() => this.draft.includedSongs().length);
  protected readonly allIncluded = computed(() => this.draft.songs().every((song) => song.included));

  protected names(names: readonly string[]): string {
    return names.join(', ');
  }

  protected duration(seconds: number | null): string {
    if (seconds === null) {
      return '';
    }
    const minutes = Math.floor(seconds / 60);
    return `${minutes}:${String(seconds % 60).padStart(2, '0')}`;
  }

  protected setTitle(song: DraftSong, value: string): void {
    this.draft.updateSong(song.externalId, { title: value.trim() });
  }

  protected setMainArtists(song: DraftSong, value: string): void {
    this.draft.updateSong(song.externalId, { mainArtists: splitNames(value) });
  }

  protected setFeaturedArtists(song: DraftSong, value: string): void {
    this.draft.updateSong(song.externalId, { featuredArtists: splitNames(value) });
  }

  protected setAlbum(song: DraftSong, value: string): void {
    this.draft.updateSong(song.externalId, { albumTitle: value.trim().replace(/\s+/g, ' ') });
  }

  protected toggleAll(included: boolean): void {
    this.draft.updateSongs(
      this.draft.songs().map((song) => song.externalId),
      { included },
    );
  }

  /** Sets the main artists and/or the album of every ticked song. Empty fields are left alone. */
  protected applyBulk(): void {
    const ids = this.draft.includedSongs().map((song) => song.externalId);
    const artists = splitNames(this.bulkArtists());
    const album = this.bulkAlbum().trim().replace(/\s+/g, ' ');
    if (artists.length > 0) {
      this.draft.updateSongs(ids, { mainArtists: artists });
    }
    if (album) {
      this.draft.updateSongs(ids, { albumTitle: album });
    }
    this.bulkArtists.set('');
    this.bulkAlbum.set('');
  }
}
