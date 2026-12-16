import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';

const SEARCH_ROUTE = /^\/search(?:\/([^?#]*))?/;

/**
 * The text in the search field, whichever skin's header shows it. Typing drives the
 * `/search/:query` route, and the field follows the URL (back/forward, links).
 */
@Injectable({ providedIn: 'root' })
export class SearchQuery {
  private readonly router = inject(Router);

  readonly query = signal('');

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(({ urlAfterRedirects }) => {
        const match = SEARCH_ROUTE.exec(urlAfterRedirects);
        this.query.set(match?.[1] ? decodeURIComponent(match[1]) : '');
      });
  }

  search(value: string): void {
    this.query.set(value);
    const trimmed = value.trim();
    void this.router.navigate(trimmed ? ['/search', trimmed] : ['/search'], {
      replaceUrl: this.router.url.startsWith('/search'),
    });
  }

  clear(): void {
    this.search('');
  }
}
