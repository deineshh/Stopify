import { DOCUMENT, DestroyRef, Injectable, inject, signal } from '@angular/core';

/** Whether this device has a connection, as far as the browser knows. */
@Injectable({ providedIn: 'root' })
export class Connection {
  private readonly window = inject(DOCUMENT).defaultView;

  private readonly _online = signal(this.window?.navigator?.onLine ?? true);
  readonly online = this._online.asReadonly();

  constructor() {
    const update = () => this._online.set(this.window!.navigator.onLine);
    this.window?.addEventListener('online', update);
    this.window?.addEventListener('offline', update);
    inject(DestroyRef).onDestroy(() => {
      this.window?.removeEventListener('online', update);
      this.window?.removeEventListener('offline', update);
    });
  }
}
