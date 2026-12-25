import { DOCUMENT, DestroyRef, Injectable, inject } from '@angular/core';
import { NavigationStart, Router } from '@angular/router';
import { SwUpdate } from '@angular/service-worker';
import { AudioEngine } from '../playback/audio-engine';

/** A phone can keep the app open for days. */
const CHECK_INTERVAL_MS = 6 * 60 * 60 * 1000;

/**
 * Switches to a new version of Stopify. The service worker opens the app from this device, so it
 * opens at once and without a connection, and downloads a new version in the background. It's
 * swapped in when the user goes to another page and no music plays.
 */
@Injectable({ providedIn: 'root' })
export class AppUpdates {
  private readonly updates = inject(SwUpdate);
  private readonly router = inject(Router);
  private readonly engine = inject(AudioEngine);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  private ready = false;

  watch(): void {
    if (!this.updates.isEnabled) {
      return;
    }
    const subscriptions = [
      this.updates.versionUpdates.subscribe(({ type }) => (this.ready ||= type === 'VERSION_READY')),
      // Files of the version that's open are gone, here and on the server.
      this.updates.unrecoverable.subscribe(() => this.document.location.reload()),
      this.router.events.subscribe((event) => {
        if (this.ready && event instanceof NavigationStart && !this.engine.playing()) {
          this.document.location.assign(event.url);
        }
      }),
    ];
    const timer = setInterval(() => void this.updates.checkForUpdate().catch(() => false), CHECK_INTERVAL_MS);
    this.destroyRef.onDestroy(() => {
      clearInterval(timer);
      subscriptions.forEach((subscription) => subscription.unsubscribe());
    });
  }
}
