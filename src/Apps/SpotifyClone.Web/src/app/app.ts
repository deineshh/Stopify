import { ChangeDetectionStrategy, Component, Injector, afterNextRender, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthStore } from '@core/auth/auth.store';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { LogoutEverywhere } from '@core/auth/logout-everywhere';
import { AppUpdates } from '@core/install/app-updates';
import { InstallApp } from '@core/install/install-app';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  constructor() {
    // Puts this device's skin and theme on <html> (also while rendering on the server).
    inject(AppearanceStore);

    // The session is browser-only (HttpOnly refresh cookie). Resolving it after the first
    // render keeps the server-rendered and hydrated markup identical.
    const auth = inject(AuthStore);
    const logoutEverywhere = inject(LogoutEverywhere);
    const installApp = inject(InstallApp);
    const appUpdates = inject(AppUpdates);
    const injector = inject(Injector);
    afterNextRender(() => {
      auth.restoreSession().subscribe();
      logoutEverywhere.watch();
      // Goes on with downloads that were interrupted. Loaded after the page: nobody waits for it.
      void import('@data/services/downloads/downloads.service').then(({ Downloads }) => injector.get(Downloads));
      installApp.watch();
      appUpdates.watch();
    });
  }
}
