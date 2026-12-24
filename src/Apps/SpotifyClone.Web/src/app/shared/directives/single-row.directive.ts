import { DestroyRef, Directive, ElementRef, PLATFORM_ID, afterNextRender, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

/**
 * Clamps a wrapping flex container to the height of its first child, so a shelf
 * only ever shows one row of cards and hides the rest (replaces mockups/js/trackItemsSizeCalc.js).
 *
 * Only the first child is observed (its size follows the container width), and the
 * height is written in the next frame so the observer never re-triggers itself.
 */
@Directive({ selector: '[appSingleRow]', exportAs: 'appSingleRow' })
export class SingleRowDirective {
  /** There's more than one row's worth. True until it's measured. */
  readonly hasMore = signal(true);

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const destroyRef = inject(DestroyRef);
    // No ResizeObserver on the server (or in jsdom): the shelf then simply keeps its natural height.
    if (!isPlatformBrowser(inject(PLATFORM_ID)) || typeof ResizeObserver === 'undefined') {
      return;
    }

    afterNextRender(() => {
      let frame = 0;
      const observer = new ResizeObserver(() => {
        cancelAnimationFrame(frame);
        frame = requestAnimationFrame(() => {
          const height = (element.firstElementChild as HTMLElement | null)?.offsetHeight ?? 0;
          element.style.height = `${height}px`;
          // More rows below, or (phones) more of the row to scroll to.
          this.hasMore.set(element.scrollHeight > height + 1 || element.scrollWidth > element.clientWidth + 1);
        });
      });
      const observeFirst = () => {
        observer.disconnect();
        if (element.firstElementChild) {
          observer.observe(element.firstElementChild);
        }
      };
      observeFirst();
      // Another card can become the first one (a shelf's filters).
      const cards = new MutationObserver(observeFirst);
      cards.observe(element, { childList: true });

      destroyRef.onDestroy(() => {
        cancelAnimationFrame(frame);
        observer.disconnect();
        cards.disconnect();
      });
    });
  }
}
