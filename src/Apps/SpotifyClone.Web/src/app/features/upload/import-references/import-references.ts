import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { switchMap } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { imageUrl } from '@core/api/media';
import { MediaApi } from '@data/api/media-api';
import { ImportAlbumOptionDto, ImportArtistOptionDto } from '@data/api/ingestion.dtos';
import { AlbumReference, ArtistReference, NewAlbumDetails, ReferenceMatch, splitNames } from '@data/models/ingestion.models';
import { ImportDraft } from '@data/services/import-draft.service';
import { ReferenceOption, ReferenceSearch, albumOption, artistOption } from '../reference-search/reference-search';

/**
 * Every artist and album the songs use: green when found in Stopify, yellow when only something
 * similar was, red when nothing was. Each one needs an existing artist/album or "Create new"
 * before the import can be saved.
 */
@Component({
  selector: 'app-import-references',
  imports: [FaIconComponent, ReferenceSearch],
  templateUrl: './import-references.html',
  styleUrl: './import-references.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportReferences {
  protected readonly draft = inject(ImportDraft);
  private readonly media = inject(MediaApi);

  /** Album key whose cover is uploading. */
  protected readonly uploadingCover = signal<string | null>(null);
  protected readonly coverError = signal<{ key: string; message: string } | null>(null);

  protected readonly imageUrl = imageUrl;
  protected readonly artistOption = artistOption;
  protected readonly albumOption = albumOption;

  protected matchIcon(match: ReferenceMatch): string {
    switch (match) {
      case 'matched':
        return 'circle-check';
      case 'close':
        return 'exclamation';
      case 'checking':
        return 'clock';
      default:
        return 'xmark';
    }
  }

  protected matchLabel(match: ReferenceMatch): string {
    switch (match) {
      case 'matched':
        return 'Found in Stopify';
      case 'close':
        return 'Something similar is in Stopify';
      case 'checking':
        return 'Looking it up…';
      default:
        return 'Not in Stopify yet';
    }
  }

  protected existingArtist(artist: ArtistReference): ImportArtistOptionDto | null {
    return artist.choice?.kind === 'existing' ? artist.choice.option : null;
  }

  protected existingAlbum(album: AlbumReference): ImportAlbumOptionDto | null {
    return album.choice?.kind === 'existing' ? album.choice.option : null;
  }

  protected newAlbum(album: AlbumReference): NewAlbumDetails | null {
    return album.choice?.kind === 'new' ? album.choice : null;
  }

  protected usesThumbnail(album: NewAlbumDetails, url: string): boolean {
    return album.cover?.kind === 'thumbnail' && album.cover.url === url;
  }

  protected uploadedCover(album: NewAlbumDetails): string | null {
    return album.cover?.kind === 'upload' ? album.cover.imageId : null;
  }

  protected isChosenArtist(artist: ArtistReference, id: string): boolean {
    return artist.choice?.kind === 'existing' && artist.choice.option.id === id;
  }

  protected isChosenAlbum(album: AlbumReference, id: string): boolean {
    return album.choice?.kind === 'existing' && album.choice.option.id === id;
  }

  protected pickArtist(artist: ArtistReference, option: ReferenceOption): void {
    if (option.artist) {
      this.draft.chooseArtist(artist.key, { kind: 'existing', option: option.artist });
    }
  }

  protected pickAlbum(album: AlbumReference, option: ReferenceOption): void {
    if (option.album) {
      this.draft.chooseAlbum(album.key, { kind: 'existing', option: option.album });
    }
  }

  protected setAlbumArtists(album: AlbumReference, text: string): void {
    this.draft.updateNewAlbum(album.key, { mainArtists: splitNames(text) });
  }

  protected useThumbnail(album: AlbumReference, url: string): void {
    this.draft.updateNewAlbum(album.key, { cover: { kind: 'thumbnail', url } });
  }

  /** Uploads a cover from the device and waits until the API has converted it. */
  protected uploadCover(album: AlbumReference, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }
    this.uploadingCover.set(album.key);
    this.coverError.set(null);
    this.media
      .uploadImage(file)
      .pipe(switchMap((imageId) => this.media.waitForImage(imageId)))
      .subscribe({
        next: (image) => {
          this.uploadingCover.set(null);
          this.draft.updateNewAlbum(album.key, { cover: { kind: 'upload', imageId: image.imageId } });
        },
        error: (error: unknown) => {
          this.uploadingCover.set(null);
          this.coverError.set({ key: album.key, message: toApiError(error).message });
        },
      });
  }
}
