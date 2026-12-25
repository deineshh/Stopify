import { DestroyRef, Injectable, PLATFORM_ID, computed, effect, inject, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import {
  Observable,
  Subject,
  catchError,
  finalize,
  map,
  of,
  shareReplay,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import { AuthApi } from './auth-api';
import { CurrentUser, RegisterRequest, RegisterResponse, TokenResponse } from './auth.models';
import { jwtIsPremium } from './jwt';
import { sessionMemory } from './session-memory';
import { toApiError } from '../api/api-error';
import { imageUrl } from '../api/media';
import { Connection } from '../connection/connection';

/** `unknown` until the refresh cookie has been tried (always `unknown` on the server). */
export type AuthStatus = 'unknown' | 'authenticated' | 'anonymous';

/** Refresh this long before the access token expires. */
const REFRESH_AHEAD_MS = 60_000;
const MIN_REFRESH_DELAY_MS = 5_000;
/** Wait before trying again when the API couldn't be reached. */
const RETRY_REFRESH_MS = 15_000;

/**
 * The signed-in session.
 *
 * - The access token is kept in memory only (never in storage), so XSS can't read it from disk.
 * - The refresh token is an HttpOnly cookie owned by the API; a page reload restores the
 *   session through `POST /auth/refresh` (see {@link restoreSession}).
 * - Refreshes are single-flight: concurrent callers share one request, which matters because
 *   the API rotates the refresh token on every use.
 * - Only the API ends a session. When it can't be reached (a phone in the metro), it's tried again;
 *   until then the app goes on as the user who was logged in here last.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly api = inject(AuthApi);
  private readonly connection = inject(Connection);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly _status = signal<AuthStatus>('unknown');
  private readonly _user = signal<CurrentUser | null>(null);
  private readonly _isPremium = signal(false);
  private accessTokenValue: string | null = null;
  private expiresAt: number | null = null;
  /** The app started without a connection: the user is the last one known here. */
  private startedOffline = false;

  private refresh$: Observable<string> | null = null;
  private restore$: Observable<AuthStatus> | null = null;
  private refreshTimer: ReturnType<typeof setTimeout> | null = null;

  readonly status = this._status.asReadonly();
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => this._status() === 'authenticated');
  /** Follows the access token, so a new subscription shows with the next one. */
  readonly isPremium = this._isPremium.asReadonly();

  /** First letter of the display name, for avatar placeholders. */
  readonly initial = computed(() => this._user()?.displayName.trim().charAt(0).toUpperCase() || '?');
  /** Their photo; null when they have none. */
  readonly avatar = computed(() => {
    const imageId = this._user()?.avatar?.imageId;
    return imageId ? imageUrl(imageId) : null;
  });

  /** The user has logged out, here or everywhere. A session that ran out doesn't count. */
  readonly ended = new Subject<void>();

  constructor() {
    effect(() => {
      const online = this.connection.online();
      untracked(() => {
        if (online && this.isAuthenticated() && (this.expiresAt ?? 0) <= Date.now()) {
          this.refresh().subscribe({ error: () => undefined });
        }
      });
    });
    inject(DestroyRef).onDestroy(() => this.cancelRefreshTimer());
  }

  accessToken(): string | null {
    return this.accessTokenValue;
  }

  /**
   * Resolves the session once per app start by trying the refresh cookie.
   * Safe to call any number of times; on the server it reports `unknown`.
   */
  restoreSession(): Observable<AuthStatus> {
    if (!this.isBrowser) {
      return of<AuthStatus>('unknown');
    }
    if (this._status() !== 'unknown') {
      return of(this._status());
    }
    this.restore$ ??= (sessionMemory.owesLogout() ? this.finishLogout() : this.refresh()).pipe(
      catchError(() => of(undefined)),
      map(() => this._status()),
      shareReplay(1),
    );
    return this.restore$;
  }

  /** Exchanges the refresh cookie for a new access token. Emits the token. */
  refresh(): Observable<string> {
    this.refresh$ ??= this.api.refresh().pipe(
      switchMap((tokens) => this.startSession(tokens)),
      tap({ error: (error: unknown) => this.onRefreshFailed(error) }),
      finalize(() => (this.refresh$ = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.refresh$;
  }

  login(identifier: string, password: string): Observable<CurrentUser | null> {
    return this.api.login({ identifier, password }).pipe(
      switchMap((tokens) => this.startSession(tokens)),
      map(() => this._user()),
      catchError((error) => throwError(() => toApiError(error))),
    );
  }

  loginWithOtp(phoneNumber: string, code: string): Observable<CurrentUser | null> {
    return this.api.verifyOtp({ phoneNumber, code }).pipe(
      switchMap((tokens) => this.startSession(tokens)),
      map(() => this._user()),
      catchError((error) => throwError(() => toApiError(error))),
    );
  }

  /** Creates the account; the API signs the new user in straight away. */
  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.api.register(request).pipe(
      switchMap((response) => this.startSession(response).pipe(map(() => response))),
      catchError((error) => throwError(() => toApiError(error))),
    );
  }

  /** Finishes the Google redirect flow with the token handed over by the API. */
  completeExternalLogin(tokens: TokenResponse): Observable<CurrentUser | null> {
    return this.startSession(tokens).pipe(map(() => this._user()));
  }

  /** Re-reads the current user (e.g. after verifying the email address). */
  reloadUser(): Observable<CurrentUser | null> {
    return this.api.me().pipe(
      tap((user) => {
        this._user.set(user);
        this.startedOffline = false;
        this.remember();
      }),
      catchError(() => of(null)),
    );
  }

  /** Ends the session on the server (best effort) and locally (always). */
  logout(): Observable<void> {
    if (this._status() !== 'authenticated') {
      this.clearSession();
      return of(undefined);
    }
    return this.api.logout().pipe(
      catchError((error: unknown) => {
        sessionMemory.setOwesLogout(toApiError(error).isNetworkError);
        return of(undefined);
      }),
      finalize(() => this.endSession()),
      map(() => undefined),
    );
  }

  /**
   * Ends every session of the user, on all their devices. Unlike `logout` it fails when the
   * server can't be reached: the others would still be logged in.
   */
  logoutEverywhere(): Observable<void> {
    return this.api.logoutEverywhere().pipe(
      tap(() => this.endSession()),
      map(() => undefined),
      catchError((error) => throwError(() => toApiError(error))),
    );
  }

  /** Forgets the session locally, and lets everyone know that it's over for good. */
  endSession(): void {
    this.clearSession();
    this.ended.next();
  }

  /** Forgets the session locally. */
  clearSession(): void {
    this.cancelRefreshTimer();
    this.accessTokenValue = null;
    this.expiresAt = null;
    this.startedOffline = false;
    this._user.set(null);
    this._isPremium.set(false);
    this.restore$ = null;
    if (this.isBrowser) {
      sessionMemory.setLastUser(null);
      this._status.set('anonymous');
    }
  }

  /** The user has logged out here, but the API couldn't be told. */
  private finishLogout(): Observable<unknown> {
    this.clearSession();
    return this.api.logout().pipe(
      tap({
        next: () => sessionMemory.setOwesLogout(false),
        error: (error: unknown) => sessionMemory.setOwesLogout(toApiError(error).isNetworkError),
      }),
    );
  }

  private startSession(tokens: TokenResponse): Observable<string> {
    sessionMemory.setOwesLogout(false);
    this.accessTokenValue = tokens.accessToken;
    this._isPremium.set(jwtIsPremium(tokens.accessToken));
    this.expiresAt = Date.parse(tokens.expiresAt);
    this.scheduleRefresh();

    const user$ = this._user() && !this.startedOffline ? of(this._user()) : this.reloadUser();
    return user$.pipe(
      tap(() => {
        this._status.set('authenticated');
        this.remember();
      }),
      map(() => tokens.accessToken),
    );
  }

  private scheduleRefresh(): void {
    this.cancelRefreshTimer();
    if (!this.isBrowser || this.expiresAt === null || Number.isNaN(this.expiresAt)) {
      return;
    }
    this.refreshIn(Math.max(this.expiresAt - Date.now() - REFRESH_AHEAD_MS, MIN_REFRESH_DELAY_MS));
  }

  private refreshIn(delay: number): void {
    this.cancelRefreshTimer();
    this.refreshTimer = setTimeout(() => this.refresh().subscribe({ error: () => undefined }), delay);
  }

  private onRefreshFailed(error: unknown): void {
    const { status, isRateLimited } = toApiError(error);
    const refused = status >= 400 && status < 500 && !isRateLimited;
    if (refused || !(this.isAuthenticated() || this.startOffline())) {
      this.clearSession();
    } else {
      this.refreshIn(RETRY_REFRESH_MS);
    }
  }

  /** Goes on as the user who was logged in here last, until the API can say whether they still are. */
  private startOffline(): boolean {
    const lastUser = this.isBrowser ? sessionMemory.lastUser() : null;
    if (!lastUser) {
      return false;
    }
    this.startedOffline = true;
    this._user.set(lastUser.user);
    this._isPremium.set(lastUser.isPremium);
    this._status.set('authenticated');
    return true;
  }

  private remember(): void {
    const user = this._user();
    if (this.isBrowser && user) {
      sessionMemory.setLastUser({ user, isPremium: this._isPremium() });
    }
  }

  private cancelRefreshTimer(): void {
    if (this.refreshTimer !== null) {
      clearTimeout(this.refreshTimer);
      this.refreshTimer = null;
    }
  }
}
