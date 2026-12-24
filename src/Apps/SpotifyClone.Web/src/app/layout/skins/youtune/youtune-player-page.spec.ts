import { TestBed } from '@angular/core/testing';
import { YoutunePlayerPage } from './youtune-player-page';
import { playbackTestBed } from '../../../testing/playback.harness';
import { trackDto } from '../../../testing/catalog.fixtures';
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
    const [upNext, lyricsTab, relatedTab] = [...el.querySelectorAll<HTMLButtonElement>('[role="tab"]')];
    return { ...bed, el, upNext, lyricsTab, relatedTab };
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

  it('lists songs like the one playing, and plays the radio of one', async () => {
    const { el, relatedTab, http, player } = await setup(null);
    relatedTab.click();
    TestBed.tick();
    http.expectOne((req) => req.url === '/api/v1/tracks/t1/related').flush([trackDto('t2'), trackDto('t3')]);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    const rows = el.querySelectorAll('app-youtune-related app-sidebar-track-row');
    expect(rows.length).toBe(2);

    const play = vi.spyOn(player, 'playOrResume').mockImplementation(() => undefined);
    rows[1].querySelector<HTMLButtonElement>('.right-sidebar__track-item--play-btn')!.click();
    expect(play).toHaveBeenCalledWith({ kind: 'radio', id: 't3', trackId: 't3' });
  });

  it('turns Lyrics off for a song without any', async () => {
    const { lyricsTab } = await setup(null);
    expect(lyricsTab.disabled).toBe(true);
  });
});
