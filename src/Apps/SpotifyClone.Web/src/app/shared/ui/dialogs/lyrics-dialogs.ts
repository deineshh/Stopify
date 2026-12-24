import { Injectable, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Track } from '@data/models/catalog.models';

/** Opens the lyrics dialog. */
@Injectable({ providedIn: 'root' })
export class LyricsDialogs {
  private readonly dialog = inject(Dialog);

  /** For whoever may edit the song (`LyricsEditor.canEdit`). Loaded on first use: few people ever open it. */
  async edit(track: Track): Promise<void> {
    const { EditLyricsDialog } = await import('./edit-lyrics-dialog');
    this.dialog.open<boolean, Track>(EditLyricsDialog, {
      backdropClass: 'dialog-backdrop',
      panelClass: 'dialog-panel',
      data: track,
      ariaLabelledBy: 'edit-lyrics-title',
    });
  }
}
