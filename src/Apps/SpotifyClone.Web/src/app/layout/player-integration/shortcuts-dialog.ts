import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { DialogRef } from '@angular/cdk/dialog';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { PlayerShortcuts } from './player-shortcuts';

const IS_MAC = typeof navigator !== 'undefined' && /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent);

/** Ctrl + / : the list of keyboard shortcuts (⌘ and ⌥ on a Mac). */
@Component({
  selector: 'app-shortcuts-dialog',
  imports: [FaIconComponent],
  template: `
    <div class="dialog shortcuts-dialog">
      <div class="dialog__header">
        <h2 id="shortcuts-dialog-title" class="dialog__title">Keyboard shortcuts</h2>
        <button class="dialog__close" type="button" title="Close" (click)="ref.close()">
          <fa-icon [icon]="['fas', 'xmark']" />
        </button>
      </div>
      <dl class="shortcuts-dialog__list">
        @for (shortcut of shortcuts; track shortcut.label) {
          <div class="shortcuts-dialog__row">
            <dt class="shortcuts-dialog__label">{{ shortcut.label }}</dt>
            <dd class="shortcuts-dialog__keys">
              @for (key of shortcut.keys; track $index) {
                <kbd class="shortcuts-dialog__key">{{ display(key) }}</kbd>
              }
            </dd>
          </div>
        }
      </dl>
    </div>
  `,
  styles: `
    .shortcuts-dialog {
      max-height: calc(100vh - 64px);
      width: 480px;
    }

    .shortcuts-dialog__list {
      display: flex;
      flex-direction: column;
      margin: 0 -8px;
      overflow-y: auto;
    }

    .shortcuts-dialog__row {
      align-items: center;
      border-radius: 4px;
      display: flex;
      gap: 16px;
      justify-content: space-between;
      padding: 8px;
    }

    .shortcuts-dialog__row:hover {
      background-color: color-mix(in srgb, var(--color-text) 7%, transparent);
    }

    .shortcuts-dialog__label {
      color: var(--color-text-muted);
      font-size: 0.875rem;
    }

    .shortcuts-dialog__keys {
      display: flex;
      flex-shrink: 0;
      gap: 4px;
      margin: 0;
    }

    .shortcuts-dialog__key {
      background-color: var(--color-raised);
      border-radius: 4px;
      font-family: inherit;
      font-size: 0.8125rem;
      font-weight: bold;
      min-width: 24px;
      padding: 4px 8px;
      text-align: center;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShortcutsDialog {
  protected readonly ref = inject(DialogRef);
  protected readonly shortcuts = inject(PlayerShortcuts).shortcuts;

  protected display(key: string): string {
    if (!IS_MAC) {
      return key;
    }
    return key === 'Ctrl' ? '⌘' : key === 'Alt' ? '⌥' : key === 'Shift' ? '⇧' : key;
  }
}
