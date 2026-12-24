import { DOCUMENT, Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ToastService } from '../notifications/toast.service';

/** Puts the link of a page in the clipboard, and says so. */
@Injectable({ providedIn: 'root' })
export class LinkSharing {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  copy(link: readonly string[]): void {
    const path = this.router.serializeUrl(this.router.createUrlTree(link));
    const failed = () => this.toast.show("Couldn't copy the link");
    if (!navigator.clipboard) {
      failed(); // Only on https or localhost.
      return;
    }
    const url = new URL(path, this.document.location.origin).href;
    navigator.clipboard.writeText(url).then(() => this.toast.show('Link copied to clipboard'), failed);
  }
}
