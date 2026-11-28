import { PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthStore } from './auth.store';
import { CurrentUser } from './auth.models';

/** Roles that may upload music (the API's `UserRoles.Creator` and everything above it). */
const UPLOADER_ROLES = ['creator', 'admin'];

/** True for creators and admins: they get "Upload music" in the Create menu. */
export function canUploadMusic(user: CurrentUser | null): boolean {
  return !!user && UPLOADER_ROLES.includes(user.role.toLowerCase());
}

/**
 * Signed-in users only; everyone else goes to `/login?redirect=…`.
 * On the server the session is unknown, so protected routes are rendered on the client
 * (see `app.routes.server.ts`) and the guard lets the server pass.
 */
export const authGuard: CanActivateFn = (_route, state) => {
  if (!isPlatformBrowser(inject(PLATFORM_ID))) {
    return true;
  }
  const router = inject(Router);
  return inject(AuthStore)
    .restoreSession()
    .pipe(
      map((status) =>
        status === 'authenticated'
          ? true
          : router.createUrlTree(['/login'], { queryParams: { redirect: state.url } }),
      ),
    );
};

/** Creators and admins only: guests go to log in, listeners go home. */
export const creatorGuard: CanActivateFn = (_route, state) => {
  if (!isPlatformBrowser(inject(PLATFORM_ID))) {
    return true;
  }
  const router = inject(Router);
  const auth = inject(AuthStore);
  return auth.restoreSession().pipe(
    map((status) => {
      if (status !== 'authenticated') {
        return router.createUrlTree(['/login'], { queryParams: { redirect: state.url } });
      }
      return canUploadMusic(auth.user()) ? true : router.createUrlTree(['/']);
    }),
  );
};

/** Sign up / log in pages: signed-in users are sent home. */
export const guestGuard: CanActivateFn = () => {
  if (!isPlatformBrowser(inject(PLATFORM_ID))) {
    return true;
  }
  const router = inject(Router);
  return inject(AuthStore)
    .restoreSession()
    .pipe(map((status) => (status === 'authenticated' ? router.createUrlTree(['/']) : true)));
};

/** Only follow same-app redirect targets (`/collection`), never `https://evil.example`. */
export function safeRedirect(target: string | null | undefined, fallback = '/'): string {
  return target && target.startsWith('/') && !target.startsWith('//') ? target : fallback;
}
