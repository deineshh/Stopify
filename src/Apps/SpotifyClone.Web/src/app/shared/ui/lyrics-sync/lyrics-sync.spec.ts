import { TestBed } from '@angular/core/testing';
import { LyricsLine } from '@data/models/lyrics.models';
import { LyricsSync } from './lyrics-sync';
import { playbackTestBed } from '../../../testing/playback.harness';

describe('LyricsSync', () => {
  const track = { id: 't1', title: 'Song t1', artists: [], album: { id: 'a1', name: '' }, cover: '', durationSeconds: 180 };

  /** `playing`: the song is on already. */
  async function setup({ playing = true } = {}) {
    const bed = playbackTestBed();
    if (playing) {
      await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    }
    const fixture = TestBed.createComponent(LyricsSync);
    fixture.componentRef.setInput('track', track);
    fixture.componentRef.setInput('words', ['One', 'Two', 'Three']);
    const finished: LyricsLine[][] = [];
    fixture.componentInstance.finished.subscribe((lines) => finished.push(lines));
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const main = () => el.querySelector<HTMLButtonElement>('.lyrics-sync__main')!;
    /** A press as the browser reports it: down, then a click. */
    const press = (at?: number) => {
      if (at !== undefined) {
        bed.engine.currentTime.set(at);
      }
      main().dispatchEvent(new MouseEvent('pointerdown', { button: 0, bubbles: true }));
      main().dispatchEvent(new MouseEvent('click', { detail: 1, bubbles: true }));
      fixture.detectChanges();
    };
    const key = (name: string, repeat = false) => {
      main().dispatchEvent(new KeyboardEvent('keydown', { key: name, repeat, bubbles: true, cancelable: true }));
      fixture.detectChanges();
    };
    const status = () => el.querySelector('[role="status"]')?.textContent;
    const next = () => el.querySelector('.next .lyrics-sync__text')?.textContent;
    const seeks = () => bed.http.match('/api/v1/me/playback/seek').forEach((req) => req.flush(null));
    return { ...bed, fixture, el, main, press, key, status, next, seeks, finished };
  }

  it('gives a line its time with every press', async () => {
    const { press, status, next, main, finished, el, engine } = await setup();
    expect(document.activeElement === main() || !document.contains(main())).toBe(true);
    expect(next()).toBe('One');
    press(5.1);
    expect(status()).toBe('1 of 3 lines');
    expect(next()).toBe('Two');
    expect(el.querySelector('.timed .lyrics-sync__time')?.textContent).toBe('0:05');
    press(8.35);
    press(12);
    expect(main().textContent?.trim()).toBe('Use these times');
    expect(finished).toEqual([]);

    press();
    expect(finished).toEqual([
      [
        { text: 'One', startMs: 5000 },
        { text: 'Two', startMs: 8250 },
        { text: 'Three', startMs: 11900 },
      ],
    ]);
    expect(engine.pause).toHaveBeenCalled();
  });

  it('works with the keyboard: holding a key is one press', async () => {
    const { engine, key, status, main, fixture, finished } = await setup();
    engine.currentTime.set(2);
    key(' ');
    key(' ', true);
    // Browsers may still click when the key goes up.
    main().click();
    fixture.detectChanges();
    expect(status()).toBe('1 of 3 lines');
    engine.currentTime.set(4);
    key('Enter');
    expect(status()).toBe('2 of 3 lines');
    // A screen reader's click comes without a key.
    engine.currentTime.set(6);
    main().click();
    main().click();
    fixture.detectChanges();
    expect(status()).toBe('3 of 3 lines');
    expect(finished).toEqual([]);

    // Now Enter means the button's click, like everywhere.
    key('Enter');
    main().click();
    expect(finished.length).toBe(1);
  });

  it('goes back to a little before the last line', async () => {
    const { engine, press, status, next, el, fixture, seeks } = await setup();
    press(10);
    press(20);
    [...el.querySelectorAll('button')].find((button) => button.textContent === 'Back one line')!.click();
    fixture.detectChanges();
    seeks();
    expect(status()).toBe('1 of 3 lines');
    expect(next()).toBe('Two');
    expect(engine.seek).toHaveBeenLastCalledWith(expect.closeTo(16.9));

    // Before the first line's time again: too early for the second.
    press(9);
    expect(status()).toBe('1 of 3 lines');
    press(18);
    expect(status()).toBe('2 of 3 lines');
  });

  it('starts the song, and nothing after it', async () => {
    const { main, press, http, status } = await setup({ playing: false });
    expect(main().textContent?.trim()).toBe('Play the song');
    press();
    const req = http.expectOne('/api/v1/me/playback/play');
    expect(req.request.body).toMatchObject({ trackIds: ['t1'], startTrackId: 't1' });
    expect(status()).toBe('0 of 3 lines');
  });

  it('goes on where it was paused', async () => {
    const { engine, main, press, fixture, status, seeks } = await setup();
    press(30);
    engine.playing.set(false);
    fixture.detectChanges();
    expect(main().textContent?.trim()).toBe('Go on');
    press(33);
    seeks();
    expect(status()).toBe('1 of 3 lines');
    expect(engine.seek).toHaveBeenLastCalledWith(expect.closeTo(26.9));
  });
});
