import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { Observable, catchError, concat, defer, last } from 'rxjs';
import { PLAYLIST_DESCRIPTION_MAX_LENGTH, PLAYLIST_NAME_MAX_LENGTH } from '@data/api/playlists-api';
import { PlaylistRef } from '@data/models/playlist.models';
import { PhotoUploadError } from '@data/services/photo-uploads.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { ApiError } from '@core/api/api-error';
import { PhotoField, photoUploadMessage } from '../photo-field/photo-field';

/**
 * Spotify's "Edit details" dialog: cover photo, name and description. A chosen photo (or
 * removing the current one) shows at once and is applied on Save, before the name and description.
 */
@Component({
  selector: 'app-edit-playlist-dialog',
  imports: [FaIconComponent, PhotoField],
  templateUrl: './edit-playlist-dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditPlaylistDialog {
  protected readonly playlist = inject<PlaylistRef>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  private readonly editor = inject(PlaylistEditor);

  protected readonly nameMax = PLAYLIST_NAME_MAX_LENGTH;
  protected readonly descriptionMax = PLAYLIST_DESCRIPTION_MAX_LENGTH;

  /** A newly chosen photo, uploaded on Save. */
  protected readonly photo = signal<File | null>(null);
  protected readonly uploading = signal(false);
  /** "Remove photo" was chosen: the cover goes back to the one made from the songs on Save. */
  protected readonly removePhoto = signal(false);

  protected readonly name = signal(this.playlist.name);
  protected readonly description = signal(this.playlist.description ?? '');
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly nameMissing = computed(() => this.name().trim() === '');
  protected readonly canSave = computed(
    () =>
      !this.saving() &&
      !this.nameMissing() &&
      this.name().length <= this.nameMax &&
      this.description().length <= this.descriptionMax,
  );

  protected save(event: Event): void {
    event.preventDefault();
    if (!this.canSave()) {
      return;
    }
    const name = this.name().trim();
    const description = this.description().trim() || null;
    const photo = this.photo();
    const removePhoto = !photo && this.removePhoto();
    const detailsChanged = name !== this.playlist.name || description !== this.playlist.description;
    if (!photo && !removePhoto && !detailsChanged) {
      this.ref.close(false);
      return;
    }

    const steps: Observable<void>[] = [];
    if (photo) {
      steps.push(
        defer(() => {
          this.uploading.set(true);
          return this.editor.changeCover(this.playlist, photo);
        }),
      );
    } else if (removePhoto) {
      steps.push(
        defer(() =>
          this.editor.removeCover(this.playlist).pipe(
            catchError((error: ApiError) => {
              throw new CoverRemovalError(error);
            }),
          ),
        ),
      );
    }
    if (detailsChanged) {
      steps.push(
        defer(() => {
          this.uploading.set(false);
          // Once the photo is in (or out), a failure here shouldn't send it again on retry.
          this.photo.set(null);
          this.removePhoto.set(false);
          return this.editor.editDetails(this.playlist, { name, description, isPublic: this.playlist.isPublic });
        }),
      );
    }

    this.saving.set(true);
    this.error.set(null);
    concat(...steps)
      .pipe(last())
      .subscribe({
        next: () => this.ref.close(true),
        error: (error: ApiError | PhotoUploadError | CoverRemovalError) => {
          this.saving.set(false);
          this.uploading.set(false);
          this.error.set(
            error instanceof PhotoUploadError
              ? coverMessage(error)
              : error instanceof CoverRemovalError
                ? removalMessage(error.apiError)
                : detailsMessage(error),
          );
        },
      });
  }
}

function detailsMessage(error: ApiError): string {
  if (error.isNetworkError) {
    return "Couldn't reach Stopify. Check your connection.";
  }
  if (error.status === 403 || error.has('Playlist.NotOwned')) {
    return 'Only the owner can edit this playlist.';
  }
  return error.has('Playlist.InvalidMetadata') ? error.message : "Couldn't save your changes. Try again.";
}

function coverMessage(error: PhotoUploadError): string {
  const { step, apiError } = error;
  return step === 'link' && (apiError.status === 403 || apiError.has('Playlist.NotOwned'))
    ? 'Only the owner can change the cover.'
    : photoUploadMessage(error);
}

/** Removing the photo failed (kept apart from the details' errors for its own messages). */
class CoverRemovalError extends Error {
  constructor(readonly apiError: ApiError) {
    super(apiError.message);
  }
}

function removalMessage(error: ApiError): string {
  if (error.isNetworkError) {
    return "Couldn't reach Stopify. Check your connection.";
  }
  if (error.status === 403 || error.has('Playlist.NotOwned')) {
    return 'Only the owner can change the cover.';
  }
  return "Couldn't remove the photo. Try again.";
}
