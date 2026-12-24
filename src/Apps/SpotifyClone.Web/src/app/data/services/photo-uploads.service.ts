import { Injectable, inject } from '@angular/core';
import { Observable, catchError, switchMap } from 'rxjs';
import { ApiError, toApiError } from '@core/api/api-error';
import { MediaApi, UploadedImage } from '../api/media-api';

export type PhotoUploadStep = 'upload' | 'processing' | 'link';

/** An upload that failed, and at which step. */
export class PhotoUploadError extends Error {
  constructor(
    readonly step: PhotoUploadStep,
    readonly apiError: ApiError,
  ) {
    super(apiError.message);
    this.name = 'PhotoUploadError';
  }
}

/** Uploads the photo of a playlist or a profile. */
@Injectable({ providedIn: 'root' })
export class PhotoUploads {
  private readonly media = inject(MediaApi);

  /**
   * Uploads a photo, waits for the API to convert it and puts it where it belongs with `link`.
   * Errors are passed on as `PhotoUploadError` (which step failed) for the edit dialogs to show.
   */
  upload(file: File, link: (image: UploadedImage) => Observable<void>): Observable<void> {
    let step: PhotoUploadStep = 'upload';
    return this.media.uploadImage(file).pipe(
      switchMap((imageId) => {
        step = 'processing';
        return this.media.waitForImage(imageId);
      }),
      switchMap((image) => {
        step = 'link';
        return link(image);
      }),
      catchError((error: unknown) => {
        throw new PhotoUploadError(step, toApiError(error));
      }),
    );
  }
}
