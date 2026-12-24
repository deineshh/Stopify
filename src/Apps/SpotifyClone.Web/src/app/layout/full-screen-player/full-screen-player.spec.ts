import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { LayoutStore } from '@core/layout/layout.store';
import { ViewportService } from '@core/layout/viewport.service';
import { FullScreenPlayer } from './full-screen-player';
import { playbackTestBed } from '../../testing/playback.harness';
import { albumDto, artistDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary } from '../../testing/library.fixtures';
import { flushLyrics, syncedLyricsDto } from '../../testing/lyrics.fixtures';

describe('FullScreenPlayer', () => {
  const root = document.documentElement;
  let fullscreenElement: Element | null = null;

  beforeEach(() => {
    fullscreenElement = null;
    Object.defineProperty(document, 'fullscreenElement', { configurable: true, get: () => fullscreenElement });
    (root as { requestFullscreen: () => Promise<void> }).requestFullscreen = vi.fn(async () => {
      fullscreenElement = root;
      document.dispatchEvent(new Event('fullscreenchange'));
    });
    (document as { exitFullscreen?: () => Promise<void> }).exitFullscreen = vi.fn(async () => {
      fullscreenElement = null;
      document.dispatchEvent(new Event('fullscreenchange'));
    });
  });

  afterEach(() => {
    delete (document as { fullscreenElement?: unknown }).fullscreenElement;
    delete (root as { requestFullscreen?: unknown }).requestFullscreen;
    delete (document as { exitFullscreen?: unknown }).exitFullscreen;
  });

  async function setup(lyrics: object | null = null, screen: 'desktop' | 'phone' = 'desktop') {
    const bed = playbackTestBed();
    if (screen === 'phone') {
      vi.spyOn(TestBed.inject(ViewportService), 'isMobile').mockReturnValue(true);
    }
    const layout = TestBed.inject(LayoutStore);
    layout.openFullScreenPlayer();
    await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    const fixture = TestBed.createComponent(FullScreenPlayer);
    fixture.detectChanges();
    TestBed.tick();
    // What the Now Playing service loads for the context ("Playing from").
    for (const req of bed.http.match('/api/v1/albums/a1')) req.flush(albumDto('a1', 'BAKPAKK'));
    for (const req of bed.http.match('/api/v1/artists/desh')) req.flush({ ...artistDto('desh', 'DESH'), bio: null, banner: null, gallery: [] });
    for (const req of bed.http.match('/api/v1/me/playback/queue')) req.flush({ currentTrack: null, tracksInQueue: [] });
    flushLyrics(bed.http, lyrics);
    TestBed.tick();
    flushAnyLibrary(bed.http); // The song menu's "Add to playlist" list.
    await bed.settle();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const click = (selector: string) => {
      el.querySelector<HTMLElement>(selector)!.click();
      fixture.detectChanges();
    };
    return { ...bed, fixture, el, click, layout };
  }

  it('shows the song over the whole screen and asks the browser for full screen', async () => {
    const { el } = await setup();
    expect(el.querySelector('.full-screen-player__title')?.textContent).toContain('Song t1');
    expect(el.querySelector('.full-screen-player__context-name')?.textContent).toContain('BAKPAKK');
    expect(el.querySelector('.full-screen-player__backdrop')?.getAttribute('style')).toContain('background-image');
    expect(root.requestFullscreen).toHaveBeenCalledTimes(1);
    expect(document.activeElement).toBe(el.querySelector('.full-screen-player__close-btn'));
  });

  it('controls the player', async () => {
    const { el, click, engine, http } = await setup();
    click('.full-screen-player__play-btn');
    expect(engine.pause).toHaveBeenCalled();
    http.expectOne('/api/v1/me/playback/sync').flush(null);
    http.expectOne('/api/v1/me/playback/pause').flush(null);

    const [shuffle, , , repeat] = [...el.querySelectorAll<HTMLButtonElement>('.full-screen-player__controls-main .full-screen-player__btn')];
    shuffle.click();
    expect(http.expectOne('/api/v1/me/playback/shuffle').request.method).toBe('PATCH');
    repeat.click();
    expect(http.expectOne('/api/v1/me/playback/repeat').request.method).toBe('PATCH');
  });

  it('shows the lyrics in place of the cover', async () => {
    const { el, click } = await setup(syncedLyricsDto());
    const button = el.querySelector('.full-screen-player__lyrics-btn')!;
    expect(button.getAttribute('aria-pressed')).toBe('false');

    click('.full-screen-player__lyrics-btn');
    expect(button.getAttribute('aria-pressed')).toBe('true');
    expect(el.querySelectorAll('.lyrics-view__line').length).toBe(4);
    expect(el.querySelector('.full-screen-player__cover')).toBeNull();

    click('.full-screen-player__lyrics-btn');
    expect(el.querySelector('app-lyrics-view')).toBeNull();
    expect(el.querySelector('.full-screen-player__cover')).toBeTruthy();
  });

  it('shows the queue in place of the cover, on phones', async () => {
    const desktop = await setup();
    expect(desktop.el.querySelector('.full-screen-player__queue-btn')).toBeNull();
    TestBed.resetTestingModule();

    const { el, click } = await setup(syncedLyricsDto(), 'phone');
    click('.full-screen-player__queue-btn');
    expect(el.querySelector('.full-screen-player__queue-btn')?.getAttribute('aria-pressed')).toBe('true');
    expect(el.querySelector('app-queue-list')?.textContent).toContain('Song t1');
    expect(el.querySelector('.full-screen-player__cover')).toBeNull();

    // Lyrics replace the queue, not the cover under it.
    click('.full-screen-player__lyrics-btn');
    expect(el.querySelector('app-queue-list')).toBeNull();
    expect(el.querySelector('app-lyrics-view')).toBeTruthy();
    click('.full-screen-player__lyrics-btn');
    expect(el.querySelector('.full-screen-player__cover')).toBeTruthy();
  });

  it('dims the lyrics button for a song without lyrics', async () => {
    const { el, click } = await setup();
    click('.full-screen-player__lyrics-btn');
    expect(el.querySelector('.full-screen-player__lyrics-btn')?.getAttribute('aria-disabled')).toBe('true');
    expect(el.querySelector('app-lyrics-view')).toBeNull();
  });

  it('closes from its button, on Escape, and when the browser leaves full screen', async () => {
    const { el, click, layout, fixture } = await setup();
    click('.full-screen-player__close-btn');
    expect(layout.fullScreenPlayer()).toBe(false);

    layout.openFullScreenPlayer();
    el.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    expect(layout.fullScreenPlayer()).toBe(false);

    layout.openFullScreenPlayer();
    await fixture.whenStable();
    await document.exitFullscreen();
    expect(layout.fullScreenPlayer()).toBe(false);
  });

  it('leaves the browser full screen it asked for when it goes away', async () => {
    const { fixture } = await setup();
    await fixture.whenStable();
    expect(document.fullscreenElement).toBe(root);
    fixture.destroy();
    expect(document.exitFullscreen).toHaveBeenCalled();
  });

  it('closes when a link in it is followed', async () => {
    const { click, layout } = await setup();
    TestBed.inject(Router).resetConfig([{ path: '**', children: [] }]);
    click('.full-screen-player__artist');
    expect(layout.fullScreenPlayer()).toBe(false);
  });
});
