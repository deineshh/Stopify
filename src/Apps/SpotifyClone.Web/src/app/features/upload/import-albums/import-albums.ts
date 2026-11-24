import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { switchMap } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { imageUrl } from '@core/api/media';
import { IMPORT_ALBUM_TITLE_MAX_LENGTH } from '@data/api/ingestion-api';
import { MediaApi } from '@data/api/media-api';
import { DraftAlbum, cleanName } from '@data/models/ingestion.models';
import { ImportDraft } from '@data/services/import-draft.service';
import { AlbumPicker } from '../album-picker/album-picker';
import { ArtistPicker } from '../artist-picker/artist-picker';
import { stateIcon, stateLabel } from '../draft-state';

/**
 * One card per album the ticked songs are on. A new album's title, main artists and cover are
 * edited here; an album that only looked like one on Stopify is settled here; and any album can
 * be swapped for one on Stopify, which moves all its songs there.
 */
@Component({
  selector: 'app-import-albums',
  imports: [FaIconComponent, AlbumPicker, ArtistPicker],
  templateUrl: './import-albums.html',
  styleUrl: './import-albums.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportAlbums {
  protected readonly draft = inject(ImportDraft);
  private readonly media = inject(MediaApi);

  protected readonly titleMaxLength = IMPORT_ALBUM_TITLE_MAX_LENGTH;
  protected readonly imageUrl = imageUrl;
  protected readonly stateIcon = stateIcon;
  protected readonly stateLabel = stateLabel;

  /** Album id whose cover is uploading. */
  protected readonly uploadingCover = signal<string | null>(null);
  protected readonly coverError = signal<{ id: string; message: string } | null>(null);
  /** Album id whose "use one on Stopify instead" search is open. */
  protected readonly swapping = signal<string | null>(null);

  protected rename(album: DraftAlbum, value: string): void {
    this.draft.updateAlbum(album.id, { title: cleanName(value) });
  }

  protected usesThumbnail(album: DraftAlbum, url: string): boolean {
    return album.cover?.kind === 'thumbnail' && album.cover.url === url;
  }

  protected uploadedCover(album: DraftAlbum): string | null {
    return album.cover?.kind === 'upload' ? album.cover.imageId : null;
  }

  protected swapTo(album: DraftAlbum, targetId: string): void {
    this.draft.moveSongsToAlbum(album.id, targetId);
    this.swapping.set(null);
  }

  /** Uploads a cover from the device and waits until the API has converted it. */
  protected uploadCover(album: DraftAlbum, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }
    this.uploadingCover.set(album.id);
    this.coverError.set(null);
    this.media
      .uploadImage(file)
      .pipe(switchMap((imageId) => this.media.waitForImage(imageId)))
      .subscribe({
        next: (image) => {
          this.uploadingCover.set(null);
          this.draft.updateAlbum(album.id, { cover: { kind: 'upload', imageId: image.imageId } });
        },
        error: (error: unknown) => {
          this.uploadingCover.set(null);
          this.coverError.set({ id: album.id, message: toApiError(error).message });
        },
      });
  }
}
