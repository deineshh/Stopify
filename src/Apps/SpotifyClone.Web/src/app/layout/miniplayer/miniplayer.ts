import {
  ApplicationRef,
  ComponentRef,
  DOCUMENT,
  EnvironmentInjector,
  Injectable,
  PLATFORM_ID,
  createComponent,
  inject,
  signal,
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { PlayerShortcuts } from '../player-integration/player-shortcuts';
import { MiniplayerView } from './miniplayer-view';

/** Chrome and Edge's Document Picture-in-Picture API (not in the DOM typings yet). */
interface DocumentPictureInPicture {
  requestWindow(options?: { width?: number; height?: number }): Promise<Window>;
  readonly window: Window | null;
}

const SIZE = { width: 320, height: 320 };

/**
 * Spotify's "Miniplayer": a small always-on-top window with the cover and the controls
 * (Document Picture-in-Picture, so Chrome and Edge only; the button is hidden elsewhere).
 * The view is rendered by this app and only moved into that window, so it stays live.
 */
@Injectable({ providedIn: 'root' })
export class Miniplayer {
  private readonly document = inject(DOCUMENT);
  private readonly appRef = inject(ApplicationRef);
  private readonly injector = inject(EnvironmentInjector);
  private readonly shortcuts = inject(PlayerShortcuts);
  private readonly appearance = inject(AppearanceStore);
  private readonly api: DocumentPictureInPicture | null =
    isPlatformBrowser(inject(PLATFORM_ID)) && 'documentPictureInPicture' in window
      ? (window as unknown as { documentPictureInPicture: DocumentPictureInPicture }).documentPictureInPicture
      : null;

  private view: ComponentRef<MiniplayerView> | null = null;
  private window: Window | null = null;

  readonly supported = this.api !== null;
  readonly isOpen = signal(false);

  toggle(): void {
    if (this.isOpen()) {
      this.close();
    } else {
      void this.open();
    }
  }

  async open(): Promise<void> {
    if (!this.api || this.isOpen()) {
      return;
    }
    let pip: Window;
    try {
      pip = await this.api.requestWindow(SIZE);
    } catch {
      return; // Blocked (e.g. not from a click) or another one is open.
    }

    // Create the view first: that adds its styles to this page, and they're copied with the rest.
    const view = createComponent(MiniplayerView, { environmentInjector: this.injector });
    this.appRef.attachView(view.hostView);
    this.copyStyles(pip.document);
    // The theme's colors are selected by attributes on <html>: give the window the same ones.
    this.appearance.attach(pip.document);
    pip.document.body.classList.add('miniplayer-window');
    pip.document.body.append(view.location.nativeElement);
    pip.document.addEventListener('keydown', (event) => this.shortcuts.handle(event));
    pip.addEventListener('pagehide', () => this.destroy(), { once: true });

    this.view = view;
    this.window = pip;
    this.isOpen.set(true);
  }

  close(): void {
    // Closing the window fires "pagehide", which cleans up.
    this.window?.close();
  }

  private destroy(): void {
    if (this.window) {
      this.appearance.detach(this.window.document);
    }
    if (this.view) {
      this.appRef.detachView(this.view.hostView);
      this.view.destroy();
    }
    this.view = null;
    this.window = null;
    this.isOpen.set(false);
  }

  private copyStyles(target: Document): void {
    const base = target.createElement('base');
    base.href = this.document.baseURI;
    target.head.append(base);
    for (const node of Array.from(this.document.head.querySelectorAll('style, link[rel="stylesheet"]'))) {
      target.head.append(node.cloneNode(true));
    }
  }
}
