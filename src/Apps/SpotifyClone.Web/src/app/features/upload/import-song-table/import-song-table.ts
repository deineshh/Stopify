import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IMPORT_TRACK_TITLE_MAX_LENGTH } from '@data/api/ingestion-api';
import { DraftSong } from '@data/models/ingestion.models';
import { ImportDraft } from '@data/services/import-draft.service';
import { AlbumPicker } from '../album-picker/album-picker';
import { ArtistPicker } from '../artist-picker/artist-picker';
import { TagPicker } from '../tag-picker/tag-picker';

/**
 * The songs read from the links. Title and Explicit are plain fields; artists, album, genres and
 * moods are lookups. The bulk fields set one of them for every ticked song (YouTube has no genres
 * or moods, so that is how most uploads fill them). The order is the order on their albums.
 * Songs imported before start unticked.
 */
@Component({
  selector: 'app-import-song-table',
  imports: [FaIconComponent, DatePipe, AlbumPicker, ArtistPicker, TagPicker],
  templateUrl: './import-song-table.html',
  styleUrl: './import-song-table.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportSongTable {
  protected readonly draft = inject(ImportDraft);
  protected readonly titleMaxLength = IMPORT_TRACK_TITLE_MAX_LENGTH;

  /** Artists for "Set the main artists of every song", until Apply. */
  protected readonly bulkArtistIds = signal<string[]>([]);
  protected readonly bulkGenreIds = signal<string[]>([]);
  protected readonly bulkMoodIds = signal<string[]>([]);
  protected readonly includedCount = computed(() => this.draft.includedSongs().length);
  protected readonly allIncluded = computed(() => this.draft.songs().every((song) => song.included));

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

  protected toggleAll(included: boolean): void {
    this.draft.updateSongs(
      this.draft.songs().map((song) => song.externalId),
      { included },
    );
  }

  /** Every ticked song gets these main artists. */
  protected applyBulkArtists(): void {
    this.draft.updateSongs(this.tickedIds(), { mainArtistIds: this.bulkArtistIds() });
    this.bulkArtistIds.set([]);
  }

  protected applyBulkGenres(): void {
    this.draft.updateSongs(this.tickedIds(), { genreIds: this.bulkGenreIds() });
    this.bulkGenreIds.set([]);
  }

  protected applyBulkMoods(): void {
    this.draft.updateSongs(this.tickedIds(), { moodIds: this.bulkMoodIds() });
    this.bulkMoodIds.set([]);
  }

  /** Required and empty on a ticked song, once Save was tried. */
  protected missing(song: DraftSong, empty: boolean): boolean {
    return empty && song.included && this.draft.showErrors();
  }

  /** Every ticked song goes onto this album. */
  protected moveAllToAlbum(albumId: string): void {
    this.draft.updateSongs(this.tickedIds(), { albumId });
  }

  private tickedIds(): string[] {
    return this.draft.includedSongs().map((song) => song.externalId);
  }
}
