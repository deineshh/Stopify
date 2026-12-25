import { Injectable, inject } from '@angular/core';
import { DownloadRef, DownloadStatus } from '@data/models/download.models';
import { Downloads } from '@data/services/downloads/downloads.service';
import { ConfirmDialogs } from '../dialogs/confirm-dialogs';

/** What the Download buttons and menus do. */
@Injectable({ providedIn: 'root' })
export class DownloadActions {
  private readonly downloads = inject(Downloads);
  private readonly confirm = inject(ConfirmDialogs);

  /** Null if it isn't downloaded. */
  status(ref: DownloadRef): DownloadStatus | null {
    return this.downloads.status(ref);
  }

  /** Downloads it, or removes the download once the user has confirmed that. */
  toggle(ref: DownloadRef, name: string): void {
    if (!this.status(ref)) {
      void this.downloads.add(ref);
      return;
    }
    this.confirm
      .ask({
        title: 'Remove from downloads?',
        message: `You won't be able to play ${name} without a connection.`,
        confirmLabel: 'Remove',
      })
      .subscribe(() => void this.downloads.remove(ref));
  }
}
