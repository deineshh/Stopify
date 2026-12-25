import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';

/** Opens the dialog that edits the signed-in user's profile. */
@Injectable({ providedIn: 'root' })
export class ProfileDialogs {
  private readonly dialog = inject(Dialog);

  /** Loaded on first use: people rarely change their name or photo. */
  async edit(): Promise<void> {
    const { EditProfileDialog } = await import('./edit-profile-dialog');
    this.dialog.open<boolean>(EditProfileDialog, {
      backdropClass: 'dialog-backdrop',
      panelClass: 'dialog-panel',
      ariaLabelledBy: 'edit-profile-title',
    });
  }
}
