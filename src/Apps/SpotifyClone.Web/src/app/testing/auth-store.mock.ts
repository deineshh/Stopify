import { computed, signal } from '@angular/core';
import { Observable, Subject, of } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { AuthStatus, AuthStore } from '@core/auth/auth.store';
import { CurrentUser } from '@core/auth/auth.models';
import { TEST_USER } from './auth.fixtures';

/** Signal-driven AuthStore stand-in for component specs. */
export function mockAuthStore(initial: AuthStatus = 'anonymous', user: CurrentUser | null = TEST_USER) {
  const status = signal<AuthStatus>(initial);
  const currentUser = signal<CurrentUser | null>(initial === 'authenticated' ? user : null);
  const mock = {
    status,
    user: currentUser,
    isAuthenticated: computed(() => status() === 'authenticated'),
    initial: computed(() => currentUser()?.displayName.charAt(0).toUpperCase() ?? '?'),
    avatar: computed(() => {
      const imageId = currentUser()?.avatar?.imageId;
      return imageId ? imageUrl(imageId) : null;
    }),
    isPremium: signal(false),
    restoreSession: vi.fn(() => of(status())),
    logout: vi.fn(() => {
      status.set('anonymous');
      currentUser.set(null);
      return of(undefined);
    }),
    logoutEverywhere: vi.fn((): Observable<void> => {
      mock.endSession();
      return of(undefined);
    }),
    ended: new Subject<void>(),
    endSession: vi.fn(() => {
      mock.clearSession();
      mock.ended.next();
    }),
    clearSession: vi.fn(() => {
      status.set('anonymous');
      currentUser.set(null);
    }),
    refresh: vi.fn((): Observable<string> => of('token')),
    reloadUser: vi.fn(() => of(currentUser())),
    signIn(next: CurrentUser = TEST_USER) {
      currentUser.set(next);
      status.set('authenticated');
    },
  };
  return { mock, provider: { provide: AuthStore, useValue: mock } };
}
