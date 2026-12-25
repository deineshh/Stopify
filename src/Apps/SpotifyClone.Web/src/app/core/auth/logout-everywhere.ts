import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { ToastService } from '../notifications/toast.service';
import { PlaybackSignals } from '../playback/playback-signals';
import { AuthStore } from './auth.store';

/** Logs the user out on all their devices, and this one when they do it on another. */
@Injectable({ providedIn: 'root' })
export class LogoutEverywhere {
  private readonly auth = inject(AuthStore);
  private readonly signals = inject(PlaybackSignals);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  /** Listens for a log out on another device. */
  watch(): void {
    this.signals.loggedOut.subscribe(() => {
      this.auth.clearSession();
      this.leave();
    });
  }

  run(): Observable<void> {
    return this.auth.logoutEverywhere().pipe(tap(() => this.leave()));
  }

  private leave(): void {
    this.toast.show('You have been logged out on all your devices.');
    // The page may be one for signed-in users.
    void this.router.navigateByUrl('/');
  }
}
