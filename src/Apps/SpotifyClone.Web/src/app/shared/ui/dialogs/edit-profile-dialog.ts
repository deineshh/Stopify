import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DialogRef } from '@angular/cdk/dialog';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { Observable, concat, defer, last } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { DISPLAY_NAME_MAX_LENGTH } from '@data/api/users-api';
import { PhotoUploadError } from '@data/services/photo-uploads.service';
import { ProfileService } from '@data/services/profile.service';
import { PhotoField, photoUploadMessage } from '../photo-field/photo-field';

/**
 * The signed-in user's photo and name. Like a playlist's, a chosen photo (or removing the
 * current one) shows at once and is applied on Save, before the name.
 */
@Component({
  selector: 'app-edit-profile-dialog',
  imports: [FaIconComponent, PhotoField],
  templateUrl: './edit-profile-dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditProfileDialog {
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  private readonly profile = inject(ProfileService);
  private readonly auth = inject(AuthStore);

  protected readonly nameMax = DISPLAY_NAME_MAX_LENGTH;
  /** As they were when the dialog opened. */
  protected readonly avatar = this.auth.avatar();
  private readonly currentName = this.auth.user()?.displayName ?? '';

  protected readonly photo = signal<File | null>(null);
  protected readonly removePhoto = signal(false);
  protected readonly uploading = signal(false);
  protected readonly name = signal(this.currentName);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly nameMissing = computed(() => this.name().trim() === '');
  protected readonly canSave = computed(
    () => !this.saving() && !this.nameMissing() && this.name().length <= this.nameMax,
  );

  protected save(event: Event): void {
    event.preventDefault();
    if (!this.canSave()) {
      return;
    }
    const name = this.name().trim();
    const photo = this.photo();

    const steps: Observable<void>[] = [];
    if (photo) {
      steps.push(
        defer(() => {
          this.uploading.set(true);
          return this.profile.changePhoto(photo);
        }),
      );
    } else if (this.removePhoto()) {
      steps.push(this.profile.removePhoto());
    }
    if (name !== this.currentName) {
      steps.push(
        defer(() => {
          this.uploading.set(false);
          // Once the photo is in (or out), a failure here shouldn't send it again on retry.
          this.photo.set(null);
          this.removePhoto.set(false);
          return this.profile.rename(name);
        }),
      );
    }
    if (!steps.length) {
      this.ref.close(false);
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    concat(...steps)
      .pipe(last())
      .subscribe({
        next: () => this.ref.close(true),
        error: (error: unknown) => {
          this.saving.set(false);
          this.uploading.set(false);
          this.error.set(error instanceof PhotoUploadError ? photoUploadMessage(error) : message(error));
        },
      });
  }
}

function message(error: unknown): string {
  return toApiError(error).isNetworkError
    ? "Couldn't reach Stopify. Check your connection."
    : "Couldn't save your changes. Try again.";
}
