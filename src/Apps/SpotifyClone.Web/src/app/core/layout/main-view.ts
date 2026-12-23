import { DestroyRef, Directive, ElementRef, inject } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { LayoutStore } from './layout.store';

/**
 * The scrolling area the pages render in (every skin's layout has one). Pages read its scroll
 * position from LayoutStore (sticky headers fade in), and every navigation starts at the top.
 */
@Directive({
  selector: '[appMainView]',
  host: { '(scroll)': 'onScroll()' },
})
export class MainView {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly layout = inject(LayoutStore);

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(() => {
        this.element.scrollTop = 0;
        this.layout.setMainScrollTop(0);
      });
  }

  protected onScroll(): void {
    this.layout.setMainScrollTop(this.element.scrollTop);
  }
}
