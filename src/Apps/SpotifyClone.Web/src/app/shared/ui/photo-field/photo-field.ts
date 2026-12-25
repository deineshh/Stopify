import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  booleanAttribute,
  computed,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { PhotoUploadError } from '@data/services/photo-uploads.service';

/** Photos the API can convert, and the largest one accepted here. */
const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'] as const;
const PHOTO_MAX_BYTES = 10 * 1024 * 1024;

/**
 * The photo of a playlist or a profile in its edit dialog. A chosen photo (or removing the
 * current one) shows at once; the dialog applies it on Save.
 */
@Component({
  selector: 'app-photo-field',
  imports: [FaIconComponent],
  templateUrl: './photo-field.html',
  styleUrl: './photo-field.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PhotoField {
  private readonly injector = inject(Injector);
  private readonly choose = viewChild.required<ElementRef<HTMLButtonElement>>('choose');

  /** What it shows until another one is chosen. */
  readonly current = input<string | null>(null);
  /** The current one was uploaded, so it can be removed. */
  readonly removable = input(false, { transform: booleanAttribute });
  readonly shape = input<'square' | 'circle'>('square');
  /** Stands in for a photo when there is none. */
  readonly icon = input<'music' | 'user'>('music');
  readonly disabled = input(false, { transform: booleanAttribute });

  /** A newly chosen photo, to upload on Save. */
  readonly photo = model<File | null>(null);
  /** "Remove photo" was chosen for the current one. */
  readonly removed = model(false);
  /** Why the chosen file can't be used; null once there's nothing wrong. */
  readonly problem = output<string | null>();

  protected readonly types = PHOTO_TYPES.join(',');
  protected readonly preview = signal<string | null>(null);
  protected readonly shown = computed(() => this.preview() ?? (this.removed() ? null : this.current()));
  /** Offered for a newly chosen photo (to drop it) or a current uploaded one. */
  protected readonly canRemove = computed(() => !!this.photo() || (this.removable() && !this.removed()));

  constructor() {
    inject(DestroyRef).onDestroy(() => this.revokePreview());
  }

  protected choosePhoto(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    // Picking the same file again after an error should still fire `change`.
    input.value = '';
    if (!file) {
      return;
    }
    if (!(PHOTO_TYPES as readonly string[]).includes(file.type)) {
      this.problem.emit('Choose a JPEG, PNG or WebP image.');
      return;
    }
    if (file.size > PHOTO_MAX_BYTES) {
      this.problem.emit('That photo is too big. Choose one under 10 MB.');
      return;
    }
    this.problem.emit(null);
    this.revokePreview();
    this.removed.set(false);
    this.photo.set(file);
    this.preview.set(URL.createObjectURL(file));
  }

  /** Drops a newly chosen photo, or marks the current one for removal. */
  protected remove(): void {
    this.problem.emit(null);
    if (this.photo()) {
      this.photo.set(null);
    } else {
      this.removed.set(true);
    }
    this.revokePreview();
    this.preview.set(null);
    // "Remove photo" may disappear with it; keep focus in the same place.
    afterNextRender(() => this.choose().nativeElement.focus(), { injector: this.injector });
  }

  private revokePreview(): void {
    const preview = this.preview();
    if (preview) {
      URL.revokeObjectURL(preview);
    }
  }
}

/** What to tell the user about an upload that failed. */
export function photoUploadMessage({ step, apiError }: PhotoUploadError): string {
  if (apiError.isNetworkError) {
    return "Couldn't reach Stopify. Check your connection.";
  }
  if (step === 'processing') {
    return 'Your photo is taking too long to process. Try again in a moment.';
  }
  return step === 'upload' ? "Couldn't upload that photo. Try another one." : "Couldn't change the photo. Try again.";
}
