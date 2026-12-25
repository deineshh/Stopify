import { DOCUMENT, DestroyRef, Injectable, inject, signal } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { Observable, filter, map, take } from 'rxjs';
import { injectApiUrl } from '../api/api.config';

/** While there's no connection, how often it looks whether the API is back. */
const PROBE_INTERVAL_MS = 15_000;
const PROBE_TIMEOUT_MS = 10_000;

/**
 * Whether Stopify can be reached. The browser says when the device has no network at all, and
 * requests that get no answer (a weak signal, a server that's down) are reported by the
 * `connectionInterceptor`. From then on it asks the API until it answers again.
 */
@Injectable({ providedIn: 'root' })
export class Connection {
  private readonly document = inject(DOCUMENT);
  private readonly window = this.document.defaultView;
  private readonly healthUrl = injectApiUrl()('/health');

  private readonly _online = signal(this.window?.navigator?.onLine ?? true);
  readonly online = this._online.asReadonly();
  private readonly online$ = toObservable(this._online);

  private probeTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    const { window, document } = this;
    if (!window) {
      return;
    }
    // The browser's word isn't enough: the network may be there without Stopify, or the other way round (localhost).
    const probe = () => void this.probe();
    const onVisible = () => {
      if (!this._online() && !document.hidden) {
        probe();
      }
    };
    window.addEventListener('offline', probe);
    window.addEventListener('online', probe);
    document.addEventListener('visibilitychange', onVisible);
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.probeTimer);
      window.removeEventListener('offline', probe);
      window.removeEventListener('online', probe);
      document.removeEventListener('visibilitychange', onVisible);
    });
    if (!this._online()) {
      probe();
    }
  }

  /** The API couldn't be reached. */
  lost(): void {
    if (this._online()) {
      this._online.set(false);
      this.probeLater();
    }
  }

  /** The API has answered. */
  reached(): void {
    clearTimeout(this.probeTimer);
    this._online.set(true);
  }

  /** Emits once, as soon as there's a connection. */
  whenOnline(): Observable<void> {
    return this.online$.pipe(
      // It may still be about a moment ago.
      filter(() => this._online()),
      take(1),
      map(() => undefined),
    );
  }

  private probeLater(): void {
    clearTimeout(this.probeTimer);
    this.probeTimer = setTimeout(() => void this.probe(), PROBE_INTERVAL_MS);
  }

  private async probe(): Promise<void> {
    if (await this.isApiThere()) {
      this.reached();
    } else {
      this._online.set(false);
      this.probeLater();
    }
  }

  private async isApiThere(): Promise<boolean> {
    try {
      return (await fetch(this.healthUrl, { cache: 'no-store', signal: AbortSignal.timeout(PROBE_TIMEOUT_MS) })).ok;
    } catch {
      return false;
    }
  }
}
