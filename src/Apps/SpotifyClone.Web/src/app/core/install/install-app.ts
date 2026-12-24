import { DOCUMENT, DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { ToastService } from '../notifications/toast.service';

/** Chrome's and Edge's event, which TypeScript doesn't know: the browser is ready to install the site. */
interface InstallPromptEvent extends Event {
  prompt(): Promise<unknown>;
}

/**
 * Puts Stopify on the home screen (or the desktop) as an app with its own window. Browsers offer
 * it on HTTPS and on localhost only, and not again once it's installed.
 */
@Injectable({ providedIn: 'root' })
export class InstallApp {
  private readonly toast = inject(ToastService);
  private readonly window = inject(DOCUMENT).defaultView;

  private readonly prompt = signal<InstallPromptEvent | null>(null);
  /** On iPhones and iPads only the user can do it, from Safari's Share menu. */
  private readonly manual = signal(false);
  readonly available = computed(() => this.prompt() !== null || this.manual());

  private readonly onPrompt = (event: Event) => {
    event.preventDefault(); // No banner: the button does it.
    this.prompt.set(event as InstallPromptEvent);
  };
  private readonly onInstalled = () => this.prompt.set(null);

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.window?.removeEventListener('beforeinstallprompt', this.onPrompt);
      this.window?.removeEventListener('appinstalled', this.onInstalled);
    });
  }

  /** Early in the browser: the event only comes once. */
  watch(): void {
    this.window?.addEventListener('beforeinstallprompt', this.onPrompt);
    this.window?.addEventListener('appinstalled', this.onInstalled);
    const navigator = this.window?.navigator as (Navigator & { standalone?: boolean }) | undefined;
    // Only Safari has `standalone`; on a Mac (no touch screen) it's true for apps in the Dock.
    this.manual.set(navigator?.standalone === false && navigator.maxTouchPoints > 1);
  }

  install(): void {
    const prompt = this.prompt();
    if (!prompt) {
      this.toast.show('In Safari, tap Share, then “Add to Home Screen”.');
      return;
    }
    this.prompt.set(null); // It works once.
    void prompt.prompt().catch(() => undefined);
  }
}
