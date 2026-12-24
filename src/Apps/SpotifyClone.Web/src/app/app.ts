import { ChangeDetectionStrategy, Component, afterNextRender, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthStore } from '@core/auth/auth.store';
import { AppearanceStore } from '@core/appearance/appearance.store';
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
    const installApp = inject(InstallApp);
    afterNextRender(() => {
      auth.restoreSession().subscribe();
      installApp.watch();
    });
  }
}
