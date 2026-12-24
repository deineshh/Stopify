import { ChangeDetectionStrategy, Component, effect, inject, input, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { LIBRARY_FILTERS, LibraryFilter } from '@data/models/library.models';
import { LibraryService } from '@data/services/library.service';
import { LibrarySidebar } from '@layout/library-sidebar/library-sidebar';

/** "Your Library" as a full page — the Library tab on phones. `?filter=albums` opens it on the albums. */
@Component({
  selector: 'app-library-page',
  imports: [LibrarySidebar],
  template: `<app-library-sidebar class="page" />`,
  styles: `
    :host {
      display: flex;
      min-height: 100%;
    }

    app-library-sidebar {
      border-radius: 0;
      flex: 1 1 auto;
      min-width: 0;
      overflow: visible;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LibraryPage {
  private readonly library = inject(LibraryService);
  private readonly router = inject(Router);

  /** Bound from the `filter` query parameter. */
  readonly filter = input<string>();

  constructor() {
    // The address picks the chip, and picking a chip changes the address, so a reload or Back keeps it.
    effect(() => {
      const filter = toFilter(this.filter());
      untracked(() => this.library.filter.set(filter));
    });
    effect(() => {
      const filter = this.library.filter();
      untracked(() => {
        if (filter !== toFilter(this.filter())) {
          void this.router.navigate([], { queryParams: { filter }, replaceUrl: true });
        }
      });
    });
  }
}

function toFilter(value: string | undefined): LibraryFilter | null {
  return LIBRARY_FILTERS.find((filter) => filter.id === value)?.id ?? null;
}
