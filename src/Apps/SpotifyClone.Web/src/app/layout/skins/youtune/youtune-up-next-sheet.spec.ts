import { TestBed } from '@angular/core/testing';
import { YoutuneUpNextSheet } from './youtune-up-next-sheet';
import { playbackTestBed } from '../../../testing/playback.harness';
import { flushLyrics, syncedLyricsDto } from '../../../testing/lyrics.fixtures';

describe('YoutuneUpNextSheet', () => {
  function setup() {
    const bed = playbackTestBed();
    const fixture = TestBed.createComponent(YoutuneUpNextSheet);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const [tab, lyricsTab] = [...el.querySelectorAll<HTMLButtonElement>('.yt-sheet__tab')];
    return { ...bed, fixture, el, tab, lyricsTab };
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

  it('shows the lyrics from their tab, if the song has them', async () => {
    const { el, tab, lyricsTab, http, startPlaying } = setup();
    expect(lyricsTab.disabled).toBe(true);

    await startPlaying({ kind: 'album', id: 'a1' }, 't1');
    flushLyrics(http, syncedLyricsDto());
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    expect(lyricsTab.disabled).toBe(false);
    lyricsTab.click();
    TestBed.tick();
    expect(el.querySelectorAll('[role="tabpanel"] .lyrics-view__line').length).toBe(4);

    // The other tab changes what the sheet shows without lowering it.
    tab.click();
    TestBed.tick();
    expect(el.classList).toContain('open');
    expect(el.querySelector('app-lyrics-view')).toBeNull();
    expect(el.querySelector('app-youtune-up-next')).toBeTruthy();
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
