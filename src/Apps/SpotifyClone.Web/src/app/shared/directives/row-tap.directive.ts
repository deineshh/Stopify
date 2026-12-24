import { DestroyRef, Directive, ElementRef, PLATFORM_ID, inject, output } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

/**
 * A tap anywhere on a song's row, on touch screens only: there it plays the song, like in the
 * phone apps (a mouse double-clicks, or uses the play button that appears on hover). The row's
 * buttons keep working; its links don't open, as they'd be hit by accident.
 */
@Directive({ selector: '[appRowTap]' })
export class RowTapDirective {
  readonly appRowTap = output<void>();

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID)) || typeof matchMedia !== 'function') {
      return;
    }
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const touchScreen = matchMedia('(hover: none)');
    const onClick = (event: MouseEvent) => {
      if (!touchScreen.matches || (event.target as Element).closest('button')) {
        return;
      }
      event.preventDefault();
      event.stopPropagation();
      this.appRowTap.emit();
    };
    // Before the links in the row get it.
    element.addEventListener('click', onClick, { capture: true });
    inject(DestroyRef).onDestroy(() => element.removeEventListener('click', onClick, { capture: true }));
  }
}
