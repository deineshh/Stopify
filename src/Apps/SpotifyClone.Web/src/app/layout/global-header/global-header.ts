import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AuthStore } from '@core/auth/auth.store';
import { InstallApp } from '@core/install/install-app';
import { LayoutStore } from '@core/layout/layout.store';
import { SearchQuery } from '@core/layout/search-query';
import { WhatsNew } from '@data/services/whats-new.service';
import { UserMenu } from './user-menu/user-menu';

/**
 * Top bar: logo, home, the global search field and account shortcuts.
 * Typing in the search field drives the `/search/:query` route.
 */
@Component({
  selector: 'app-global-header',
  imports: [RouterLink, FaIconComponent, UserMenu],
  templateUrl: './global-header.html',
  styleUrl: './global-header.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'global-header layout-section', role: 'banner' },
})
export class GlobalHeader {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);
  protected readonly installApp = inject(InstallApp);
  protected readonly layout = inject(LayoutStore);
  protected readonly whatsNew = inject(WhatsNew);

  protected readonly search = inject(SearchQuery);
  private readonly currentUrl = signal('/');

  /** Sign up / log in bring people back to the page they were on. */
  protected readonly returnTo = computed(() => {
    const url = this.currentUrl();
    return url === '/' || url.startsWith('/login') || url.startsWith('/signup') ? {} : { redirect: url };
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(({ urlAfterRedirects }) => this.currentUrl.set(urlAfterRedirects));
  }
}
