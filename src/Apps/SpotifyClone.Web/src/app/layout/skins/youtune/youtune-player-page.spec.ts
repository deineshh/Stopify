import { TestBed } from '@angular/core/testing';
import { YoutunePlayerPage } from './youtune-player-page';
import { playbackTestBed } from '../../../testing/playback.harness';
import { flushLyrics, syncedLyricsDto } from '../../../testing/lyrics.fixtures';

describe('YoutunePlayerPage', () => {
  async function setup(lyrics: object | null) {
    const bed = playbackTestBed();
    const fixture = TestBed.createComponent(YoutunePlayerPage);
    fixture.detectChanges();
    await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    flushLyrics(bed.http, lyrics);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    const el = fixture.nativeElement as HTMLElement;
    const [upNext, lyricsTab] = [...el.querySelectorAll<HTMLButtonElement>('[role="tab"]')];
    return { el, upNext, lyricsTab };
  }

  it('switches between Up next and Lyrics', async () => {
    const { el, upNext, lyricsTab } = await setup(syncedLyricsDto());
    expect(upNext.getAttribute('aria-selected')).toBe('true');
    expect(el.querySelector('app-youtune-up-next')).toBeTruthy();

    lyricsTab.click();
    TestBed.tick();
    expect(lyricsTab.getAttribute('aria-selected')).toBe('true');
    expect(el.querySelector('[role="tabpanel"]')?.getAttribute('aria-labelledby')).toBe(lyricsTab.id);
    expect(el.querySelectorAll('.lyrics-view__line').length).toBe(4);
    expect(el.querySelector('app-youtune-up-next')).toBeNull();
  });

  it('turns Lyrics off for a song without any', async () => {
    const { lyricsTab } = await setup(null);
    expect(lyricsTab.disabled).toBe(true);
  });
});
