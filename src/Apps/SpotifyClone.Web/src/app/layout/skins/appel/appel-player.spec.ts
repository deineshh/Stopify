import { TestBed } from '@angular/core/testing';
import { LayoutStore } from '@core/layout/layout.store';
import { AppelPlayer } from './appel-player';
import { playbackTestBed } from '../../../testing/playback.harness';
import { flushLyrics, syncedLyricsDto } from '../../../testing/lyrics.fixtures';

describe('AppelPlayer', () => {
  async function setup(lyrics: object | null) {
    const bed = playbackTestBed();
    const fixture = TestBed.createComponent(AppelPlayer);
    fixture.detectChanges();
    await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    flushLyrics(bed.http, lyrics);
    await bed.settle();
    const button = (title: string) =>
      (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(`.ap-player__extras [title="${title}"]`)!;
    return { button, layout: TestBed.inject(LayoutStore) };
  }

  it('opens and closes the lyrics, in the same place as Playing Next', async () => {
    const { button, layout } = await setup(syncedLyricsDto());
    button('Lyrics').click();
    TestBed.tick();
    expect(layout.rightPanel()).toBe('lyrics');
    expect(button('Hide Lyrics').getAttribute('aria-pressed')).toBe('true');

    button('Playing Next').click();
    TestBed.tick();
    expect(layout.rightPanel()).toBe('queue');
    button('Lyrics').click();
    TestBed.tick();
    button('Hide Lyrics').click();
    expect(layout.rightPanel()).toBeNull();
  });

  it('turns Lyrics off for a song without any, unless they are open', async () => {
    const { button, layout } = await setup(null);
    expect(button('Lyrics').disabled).toBe(true);

    layout.openRightPanel('lyrics');
    TestBed.tick();
    expect(button('Hide Lyrics').disabled).toBe(false);
  });
});
