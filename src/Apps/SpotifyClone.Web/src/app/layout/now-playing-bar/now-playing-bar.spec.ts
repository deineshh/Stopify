import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Location } from '@angular/common';
import { Router, provideRouter } from '@angular/router';
import { NowPlayingBar } from './now-playing-bar';
import { LayoutStore } from '@core/layout/layout.store';
import { ViewportService } from '@core/layout/viewport.service';
import { DEVICE_ID } from '@core/playback/device-id';
import { PlayerService } from '@data/services/player.service';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { fakeAudioEngine } from '../../testing/audio-engine.fake';
import { flushLikedSongsLookup } from '../../testing/library.fixtures';
import { flushLyrics, syncedLyricsDto } from '../../testing/lyrics.fixtures';

describe('NowPlayingBar', () => {
  function setup(options: { mobile?: boolean } = {}) {
    const audio = fakeAudioEngine();
    const viewport = options.mobile
      ? [{ provide: ViewportService, useValue: { isMobile: signal(true), isBelowLaptop: signal(true), isBelowDesktop: signal(true) } }]
      : [];
    TestBed.configureTestingModule({
      providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider, audio.provider, { provide: DEVICE_ID, useValue: 'd1' }, ...viewport],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(NowPlayingBar);
    fixture.detectChanges();
    http.expectOne('/api/v1/me/playback').flush(null, { status: 404, statusText: 'Not Found' });
    const el = fixture.nativeElement as HTMLElement;
    const render = async () => {
      flushLikedSongsLookup(http);
      flushLyrics(http);
      await TestBed.inject(ApplicationRef).whenStable();
      fixture.detectChanges();
    };
    const click = (selector: string) => {
      el.querySelector<HTMLButtonElement>(selector)!.click();
      fixture.detectChanges();
    };
    return { el, http, render, click, engine: audio.engine, layout: TestBed.inject(LayoutStore), player: TestBed.inject(PlayerService) };
  }

  async function startPlaying(ctx: ReturnType<typeof setup>, lyrics: object | null = null) {
    ctx.player.play({ kind: 'album', id: 'a1' });
    ctx.http.expectOne('/api/v1/me/playback/play').flush({ hlsUrl: '/audio/x/media_0.m3u8', dashUrl: null, startPositionMs: 0, trackId: 't1' });
    ctx.http.expectOne('/api/v1/tracks/t1').flush({
      id: 't1',
      title: 'PANNONIA',
      duration: '00:02:27',
      releaseDate: null,
      containsExplicitContent: false,
      status: 'published',
      audioFileId: 'x',
      albumId: 'a1',
      mainArtists: [
        { id: 'desh', name: 'DESH', status: 'Verified', ownerId: null, avatar: null },
        { id: 'yf', name: 'Young Fly', status: 'Verified', ownerId: null, avatar: null },
      ],
      featuredArtists: [],
      genres: [],
      moods: [],
    });
    ctx.http.expectOne('/api/v1/albums/a1').flush({ id: 'a1', title: 'BAKPAKK', releaseDate: null, status: 'p', type: 'extended_play', cover: null, mainArtists: [], tracks: [] });
    TestBed.tick();
    flushLyrics(ctx.http, lyrics);
    await ctx.render();
  }

  it('is empty, with disabled controls, until something plays', () => {
    const { el } = setup();
    expect(el.classList).toContain('empty');
    expect(el.querySelector('.now-playing-bar__track-info--title-span')).toBeNull();
    expect(el.querySelector<HTMLButtonElement>('.now-playing-bar__player--play-btn')?.disabled).toBe(true);
    expect(el.querySelector('.now-playing-bar__player--playback-position')?.textContent?.trim()).toBe('-:--');
  });

  it('shows the playing track and pauses it', async () => {
    const ctx = setup();
    await startPlaying(ctx);
    const { el, click, engine, http } = ctx;

    expect(el.querySelector('.now-playing-bar__track-info--title-span')?.textContent).toContain('PANNONIA');
    expect(el.querySelectorAll('.now-playing-bar__track-info--artist-anchor').length).toBe(2);
    expect(el.querySelector('.now-playing-bar__player--playback-duration')?.textContent?.trim()).toBe('3:00');
    expect(el.querySelector('.now-playing-bar__player--play-btn')?.getAttribute('title')).toBe('Pause');

    click('.now-playing-bar__player--play-btn');
    expect(engine.pause).toHaveBeenCalled();
    expect(el.querySelector('.now-playing-bar__player--play-btn')?.getAttribute('title')).toBe('Play');
    http.expectOne('/api/v1/me/playback/sync').flush(null);
    http.expectOne('/api/v1/me/playback/pause').flush(null);
  });

  it('sends shuffle, repeat and skips to the server', async () => {
    const ctx = setup();
    await startPlaying(ctx);
    const { el, click, http, render } = ctx;

    click('.now-playing-bar__player--shuffle-btn');
    http.expectOne('/api/v1/me/playback/shuffle').flush({ isShuffled: true });
    await render();
    expect(el.querySelector('.now-playing-bar__player--shuffle-btn')?.classList).toContain('active');

    const repeat = () => el.querySelector<HTMLButtonElement>('.now-playing-bar__player--repeat-btn')!;
    click('.now-playing-bar__player--repeat-btn');
    http.expectOne('/api/v1/me/playback/repeat').flush({ repeatMode: 'All' });
    await render();
    expect(repeat().classList).toContain('active');
    expect(repeat().querySelector('.now-playing-bar__repeat-one-badge')).toBeNull();
    expect(repeat().getAttribute('aria-label')).toBe('Repeat: all');

    click('.now-playing-bar__player--repeat-btn');
    http.expectOne('/api/v1/me/playback/repeat').flush({ repeatMode: 'Track' });
    await render();
    // Repeat-one: still lit, with a "1".
    expect(repeat().classList).toContain('repeat-one');
    expect(repeat().querySelector('.now-playing-bar__repeat-one-badge')?.textContent).toBe('1');
    expect(repeat().getAttribute('aria-label')).toBe('Repeat: one song');
    expect(repeat().title).toBe('Disable repeat');

    click('.now-playing-bar__player--next-btn');
    http.expectOne('/api/v1/me/playback/next').flush({ hlsUrl: null, dashUrl: null, startPositionMs: null, trackId: null });
  });

  it('opens and closes the Now Playing view from the cover', async () => {
    const ctx = setup();
    await startPlaying(ctx);
    const { el, click, layout } = ctx;
    layout.closeRightPanel();
    ctx.render();
    click('.now-playing-bar__img-group--btn');
    expect(layout.rightPanel()).toBe('now-playing');
    expect(el.querySelector('.now-playing-bar__img-group--btn')?.getAttribute('title')).toBe('Hide Now Playing view');
    click('.now-playing-bar__img-group--btn');
    expect(layout.rightPanel()).toBeNull();
  });

  it('opens and closes the queue panel', () => {
    const { el, click, layout } = setup();
    click('.now-playing-bar__queue-btn');
    expect(layout.rightPanel()).toBe('queue');
    expect(el.querySelector('.now-playing-bar__queue-btn')?.getAttribute('aria-pressed')).toBe('true');
    click('.now-playing-bar__queue-btn');
    expect(layout.rightPanel()).toBeNull();
  });

  it('opens the full screen player', async () => {
    const ctx = setup();
    await startPlaying(ctx);
    ctx.click('.now-playing-bar__full-screen-btn');
    expect(ctx.layout.fullScreenPlayer()).toBe(true);
  });

  describe('lyrics button', () => {
    const lyricsButton = (el: HTMLElement) => el.querySelector<HTMLButtonElement>('.now-playing-bar__lyrics-btn')!;

    function spyOnNavigation() {
      return {
        navigate: vi.spyOn(TestBed.inject(Router), 'navigateByUrl'),
        back: vi.spyOn(TestBed.inject(Location), 'back'),
      };
    }

    beforeEach(() => TestBed.configureTestingModule({ providers: [provideRouter([{ path: '**', children: [] }])] }));

    it('is dimmed for a song without lyrics', async () => {
      const ctx = setup();
      await startPlaying(ctx);
      const { navigate } = spyOnNavigation();
      expect(lyricsButton(ctx.el).getAttribute('aria-disabled')).toBe('true');
      expect(lyricsButton(ctx.el).title).toBe("Lyrics aren't available for this song");
      ctx.click('.now-playing-bar__lyrics-btn');
      expect(navigate).not.toHaveBeenCalled();
    });

    it('opens the lyrics page and goes back from it', async () => {
      const ctx = setup();
      await startPlaying(ctx, syncedLyricsDto());
      const { navigate, back } = spyOnNavigation();
      expect(lyricsButton(ctx.el).hasAttribute('aria-disabled')).toBe(false);
      expect(lyricsButton(ctx.el).title).toBe('Lyrics');

      ctx.click('.now-playing-bar__lyrics-btn');
      expect(navigate).toHaveBeenCalledWith('/lyrics');
      await ctx.render();
      expect(lyricsButton(ctx.el).getAttribute('aria-pressed')).toBe('true');

      ctx.click('.now-playing-bar__lyrics-btn');
      expect(back).toHaveBeenCalledTimes(1);
    });

    it('closes a lyrics page it did not open by going home, with or without lyrics', async () => {
      const ctx = setup();
      await startPlaying(ctx);
      await TestBed.inject(Router).navigateByUrl('/lyrics');
      await ctx.render();
      const { navigate, back } = spyOnNavigation();
      expect(lyricsButton(ctx.el).hasAttribute('aria-disabled')).toBe(false);

      ctx.click('.now-playing-bar__lyrics-btn');
      expect(navigate).toHaveBeenCalledWith('/');
      expect(back).not.toHaveBeenCalled();
    });
  });

  it('hides the Miniplayer where the browser lacks it', () => {
    const { el } = setup();
    // jsdom has no Document Picture-in-Picture.
    expect(el.querySelector('.now-playing-bar__miniplayer-btn')).toBeNull();
  });

  it('opens the device list from "Connect to a device"', () => {
    const { el, click } = setup();
    click('.now-playing-bar__connect-to-device-btn');
    expect(el.querySelector('.now-playing-bar__connect-to-device-btn')?.getAttribute('aria-expanded')).toBe('true');
    expect(document.querySelector('.device-picker')?.textContent).toContain('This web browser');
  });

  it('opens the expanded player from the mini player on phones', async () => {
    const ctx = setup({ mobile: true });
    await startPlaying(ctx);
    const { el, click, layout } = ctx;
    // The title isn't a link there: a tap anywhere on the song opens the player.
    expect(el.querySelector('.now-playing-bar__track-info--title-anchor')?.hasAttribute('href')).toBe(false);
    click('.now-playing-bar__track-info--title-anchor');
    expect(layout.fullScreenPlayer()).toBe(true);

    layout.closeFullScreenPlayer();
    click('.now-playing-bar__img-group--btn');
    expect(layout.fullScreenPlayer()).toBe(true);
    expect(layout.rightPanel()).not.toBe('now-playing');
  });
});
