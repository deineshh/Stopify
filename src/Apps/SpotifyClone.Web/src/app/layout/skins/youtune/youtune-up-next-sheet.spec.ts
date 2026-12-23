import { TestBed } from '@angular/core/testing';
import { YoutuneUpNextSheet } from './youtune-up-next-sheet';
import { playbackTestBed } from '../../../testing/playback.harness';

describe('YoutuneUpNextSheet', () => {
  function setup() {
    playbackTestBed();
    const fixture = TestBed.createComponent(YoutuneUpNextSheet);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const tab = el.querySelector<HTMLButtonElement>('.yt-sheet__tab')!;
    return { fixture, el, tab };
  }

  it('raises and lowers the Up next list from its tab', () => {
    const { fixture, el, tab } = setup();
    expect(tab.getAttribute('aria-expanded')).toBe('false');
    expect(el.querySelector('app-youtune-up-next')).toBeNull();

    tab.click();
    fixture.detectChanges();
    expect(tab.getAttribute('aria-expanded')).toBe('true');
    expect(el.classList).toContain('open');
    expect(el.querySelector('[role="tabpanel"] app-youtune-up-next')).toBeTruthy();

    tab.click();
    fixture.detectChanges();
    expect(el.classList).not.toContain('open');
    expect(el.querySelector('app-youtune-up-next')).toBeNull();
  });

  it('takes the first Escape to lower itself, so the player stays open', () => {
    const { fixture, el, tab } = setup();
    const playerSaw = vi.fn();
    document.body.addEventListener('keydown', playerSaw);
    try {
      document.body.appendChild(el);
      tab.click();
      fixture.detectChanges();

      tab.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
      fixture.detectChanges();
      expect(el.classList).not.toContain('open');
      expect(playerSaw).not.toHaveBeenCalled();

      tab.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
      expect(playerSaw).toHaveBeenCalledTimes(1);
    } finally {
      document.body.removeEventListener('keydown', playerSaw);
      el.remove();
    }
  });
});
