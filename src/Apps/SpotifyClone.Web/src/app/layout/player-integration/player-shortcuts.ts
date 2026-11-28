import { DOCUMENT, Injectable, inject } from '@angular/core';
import { LayoutStore } from '@core/layout/layout.store';
import { LikedSongs } from '@data/services/liked-songs.service';
import { PlayerService } from '@data/services/player.service';

/** One keyboard shortcut, as listed in the shortcuts dialog. */
export interface Shortcut {
  /** What it does. */
  label: string;
  /** Keys as shown to the user, e.g. ['Ctrl', '→']. */
  keys: readonly string[];
}

const SEEK_STEP_SECONDS = 5;
const VOLUME_STEP = 10;

/**
 * Spotify's keyboard shortcuts for the player (support.spotify.com "keyboard shortcuts"):
 * Space play/pause, Ctrl/Cmd + ←/→ previous/next, Shift + ←/→ seek, Ctrl/Cmd + ↑/↓ volume,
 * Ctrl/Cmd + S shuffle (Alt + S on a Mac), Ctrl/Cmd + R repeat (Alt + R), Alt + Shift + B like,
 * M mute, Alt + Shift + R the Now Playing view, Ctrl/Cmd + K search, Ctrl/Cmd + / this list.
 *
 * Keys typed into a field, or Space on a button or link, are left alone.
 */
@Injectable({ providedIn: 'root' })
export class PlayerShortcuts {
  private readonly document = inject(DOCUMENT);
  private readonly player = inject(PlayerService);
  private readonly likedSongs = inject(LikedSongs);
  private readonly layout = inject(LayoutStore);

  /** Set by the shell: opens the shortcuts dialog. */
  showHelp: () => void = () => undefined;

  readonly shortcuts: readonly Shortcut[] = [
    { label: 'Play / pause', keys: ['Space'] },
    { label: 'Next song', keys: ['Ctrl', '→'] },
    { label: 'Previous song', keys: ['Ctrl', '←'] },
    { label: 'Seek forward', keys: ['Shift', '→'] },
    { label: 'Seek backward', keys: ['Shift', '←'] },
    { label: 'Volume up', keys: ['Ctrl', '↑'] },
    { label: 'Volume down', keys: ['Ctrl', '↓'] },
    { label: 'Mute / unmute', keys: ['M'] },
    { label: 'Shuffle', keys: ['Ctrl', 'S'] },
    { label: 'Repeat', keys: ['Ctrl', 'R'] },
    { label: 'Like / unlike the song', keys: ['Alt', 'Shift', 'B'] },
    { label: 'Now Playing view', keys: ['Alt', 'Shift', 'R'] },
    { label: 'Search', keys: ['Ctrl', 'K'] },
    { label: 'Keyboard shortcuts', keys: ['Ctrl', '/'] },
  ];

  /**
   * Handles a keydown: runs the shortcut it is, if any, and stops the browser's default for it.
   * Returns nothing on purpose: bound as `(document:keydown)="shortcuts.handle($event)"`, a `false`
   * result would make Angular cancel every other key (no typing anywhere).
   */
  handle(event: KeyboardEvent): void {
    if (event.defaultPrevented || event.isComposing) {
      return;
    }
    const action = this.actionFor(event);
    if (action) {
      event.preventDefault();
      action();
    }
  }

  private actionFor(event: KeyboardEvent): (() => void) | null {
    const ctrl = event.ctrlKey || event.metaKey;
    const { altKey: alt, shiftKey: shift } = event;
    const key = event.key.length === 1 ? event.key.toLowerCase() : event.key;
    const typing = isTyping(event.target);

    // In a dialog (editing a playlist, the shortcuts list) keys belong to the dialog; only the
    // shortcuts-list toggle still works.
    if (inDialog(event.target) && !(ctrl && (key === '/' || key === '?'))) {
      return null;
    }

    // Shortcuts with Ctrl/Cmd or Alt work everywhere, even in a field.
    if (ctrl && !alt && !shift) {
      switch (key) {
        case 'ArrowRight':
          return typing ? null : () => this.player.next();
        case 'ArrowLeft':
          return typing ? null : () => this.player.previous();
        case 'ArrowUp':
          return typing ? null : () => this.player.changeVolume(VOLUME_STEP);
        case 'ArrowDown':
          return typing ? null : () => this.player.changeVolume(-VOLUME_STEP);
        case 's':
          return () => this.player.toggleShuffle();
        case 'r':
          return () => this.player.cycleRepeat();
        case 'k':
          return () => this.focusSearch();
        case '/':
        case '?':
          return () => this.showHelp();
      }
      return null;
    }
    if (alt && !ctrl) {
      // On a Mac, Alt (Option) changes event.key; event.code is the physical key.
      const code = event.code;
      if (shift && code === 'KeyB') {
        return () => this.likeCurrentSong();
      }
      if (shift && code === 'KeyR') {
        return () => this.layout.toggleRightPanel('now-playing');
      }
      if (!shift && code === 'KeyS') {
        return () => this.player.toggleShuffle();
      }
      if (!shift && code === 'KeyR') {
        return () => this.player.cycleRepeat();
      }
      return null;
    }
    if (typing || alt || ctrl) {
      return null;
    }
    if (shift) {
      if (key === 'ArrowRight' && !isSlider(event.target)) {
        return () => this.player.seekBy(SEEK_STEP_SECONDS);
      }
      if (key === 'ArrowLeft' && !isSlider(event.target)) {
        return () => this.player.seekBy(-SEEK_STEP_SECONDS);
      }
      return null;
    }
    if (key === ' ' && !isInteractive(event.target)) {
      return () => this.player.togglePlay();
    }
    if (key === 'm' && !isInteractive(event.target)) {
      return () => this.player.toggleMute();
    }
    return null;
  }

  private likeCurrentSong(): void {
    const track = this.player.track();
    if (track) {
      this.likedSongs.toggle(track);
    }
  }

  private focusSearch(): void {
    const input = this.document.querySelector<HTMLInputElement>('#global-search-input');
    input?.focus();
    input?.select();
  }
}

// Elements are checked by shape, not `instanceof`: keys also come from the Miniplayer window,
// whose elements belong to another window (another HTMLElement).
function asElement(target: EventTarget | null): HTMLElement | null {
  return target && typeof (target as Element).closest === 'function' ? (target as HTMLElement) : null;
}

const NON_TEXT_INPUTS = ['button', 'checkbox', 'radio', 'range', 'submit', 'reset', 'color', 'file', 'image'];

function isTyping(target: EventTarget | null): boolean {
  const element = asElement(target);
  if (!element) {
    return false;
  }
  if (element.isContentEditable || element.tagName === 'TEXTAREA' || element.tagName === 'SELECT') {
    return true;
  }
  return element.tagName === 'INPUT' && !NON_TEXT_INPUTS.includes((element as HTMLInputElement).type);
}

/** Space on these clicks them; leave it to them. */
function isInteractive(target: EventTarget | null): boolean {
  return !!asElement(target)?.closest(
    'button, a[href], input, select, textarea, [role="button"], [role="menuitem"], [role="slider"], [role="option"], [contenteditable="true"]',
  );
}

function inDialog(target: EventTarget | null): boolean {
  return !!asElement(target)?.closest('[role="dialog"], [role="alertdialog"]');
}

function isSlider(target: EventTarget | null): boolean {
  return !!asElement(target)?.closest('[role="slider"], input[type="range"]');
}
