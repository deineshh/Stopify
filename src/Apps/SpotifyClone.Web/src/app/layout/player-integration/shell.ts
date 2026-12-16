import { inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { MediaSessionSync } from './media-session';
import { PlayerShortcuts } from './player-shortcuts';

/**
 * What every skin's layout does once: media keys / lock screen controls and the keyboard
 * shortcuts (Ctrl + / opens their list). Call it in the layout's constructor and pass
 * document keydown events to the returned shortcuts (`host: { '(document:keydown)': … }`).
 */
export function setUpShell(): PlayerShortcuts {
  const shortcuts = inject(PlayerShortcuts);
  const dialog = inject(Dialog);
  inject(MediaSessionSync).start();
  shortcuts.showHelp = () => void openShortcuts(dialog);
  return shortcuts;
}

/** Loaded on first use; a second press closes it. */
async function openShortcuts(dialog: Dialog): Promise<void> {
  const { ShortcutsDialog } = await import('./shortcuts-dialog');
  const open = dialog.openDialogs.find((ref) => ref.componentInstance instanceof ShortcutsDialog);
  if (open) {
    open.close();
    return;
  }
  if (dialog.openDialogs.length === 0) {
    dialog.open(ShortcutsDialog, {
      backdropClass: 'dialog-backdrop',
      panelClass: 'dialog-panel',
      ariaLabelledBy: 'shortcuts-dialog-title',
    });
  }
}
