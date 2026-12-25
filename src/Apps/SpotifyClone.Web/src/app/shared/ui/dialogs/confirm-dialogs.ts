import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Observable, filter, map } from 'rxjs';
import { ConfirmDialog, ConfirmDialogData } from './confirm-dialog';

/** Asks before something that can't be undone. */
@Injectable({ providedIn: 'root' })
export class ConfirmDialogs {
  private readonly dialog = inject(Dialog);

  /** Emits once the user says yes, and never if they don't. */
  ask(data: ConfirmDialogData): Observable<void> {
    return this.dialog
      .open<boolean, ConfirmDialogData>(ConfirmDialog, {
        backdropClass: 'dialog-backdrop',
        panelClass: 'dialog-panel',
        role: 'alertdialog',
        ariaLabelledBy: 'confirm-dialog-title',
        data,
      })
      .closed.pipe(
        filter(Boolean),
        map(() => undefined),
      );
  }
}
