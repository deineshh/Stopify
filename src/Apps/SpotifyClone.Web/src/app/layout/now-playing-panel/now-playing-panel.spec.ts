import { TestBed } from '@angular/core/testing';
import { NowPlayingPanel } from './now-playing-panel';
import { playbackTestBed } from '../../testing/playback.harness';
import { albumDto, artistDto, trackDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary } from '../../testing/library.fixtures';
import { LayoutStore } from '@core/layout/layout.store';
import { ToastService } from '@core/notifications/toast.service';

describe('NowPlayingPanel', () => {
  function setup() {
    const bed = playbackTestBed();
    const fixture = TestBed.createComponent(NowPlayingPanel);
    fixture.detectChanges();
    const render = async () => {
      TestBed.tick();
      flushAnyLibrary(bed.http); // The song menu's "Add to playlist" list.
      await bed.settle();
      fixture.detectChanges();
    };
    return { ...bed, fixture, render, el: fixture.nativeElement as HTMLElement };
  }

  it('has an empty state before anything plays', () => {
    const { el } = setup();
    expect(el.querySelector('.now-playing-view__empty--title')?.textContent).toContain('Nothing playing yet');
  });

  it('shows the song, its context, artist, credits and the next song', async () => {
    const { el, http, startPlaying, render } = setup();
    await startPlaying({ kind: 'album', id: 'a1' }, 't1', { featuredArtists: [artistDto('yf', 'Young Fly')] });
    TestBed.tick();
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1', 'BAKPAKK'));
    http.expectOne('/api/v1/artists/desh').flush({
      ...artistDto('desh', 'DESH'),
      bio: 'Hungarian rapper.',
      banner: null,
      gallery: [],
    });
    http.expectOne('/api/v1/me/playback/queue').flush({ currentTrack: trackDto('t1'), tracksInQueue: [trackDto('t2')] });
    await render();

    expect(el.querySelector('.now-playing-view__header--title-text')?.textContent).toContain('BAKPAKK');
    expect(el.querySelector('.now-playing-view__header--title-anchor')?.getAttribute('href')).toBe('/album/a1');
    expect(el.querySelector('.now-playing-view__track--title-span')?.textContent).toContain('Song t1');
    expect(el.querySelector('.now-playing-view__artist-info--artist-span')?.textContent).toContain('DESH');
    expect(el.querySelector('.now-playing-view__artist-info--monthly-listeners')?.textContent).toContain('Verified Artist');
    expect(el.querySelector('.now-playing-view__artist-info--description')?.textContent).toContain('Hungarian rapper.');
    const roles = [...el.querySelectorAll('.now-playing-view__credits--artist-role')].map((r) => r.textContent?.trim());
    expect(roles).toEqual(['Main Artist', 'Featured Artist']);
    expect(el.querySelector('.now-playing-view__next app-sidebar-track-row')?.textContent).toContain('Song t2');
  });

  it('follows the artist', async () => {
    const { el, http, startPlaying, render, fixture } = setup();
    await startPlaying({ kind: 'album', id: 'a1' }, 't1');
    TestBed.tick();
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1'));
    http.expectOne('/api/v1/artists/desh').flush({ ...artistDto('desh', 'DESH'), bio: null, banner: null, gallery: [] });
    http.expectOne('/api/v1/me/playback/queue').flush({ currentTrack: null, tracksInQueue: [] });
    await render();

    const follow = el.querySelector<HTMLButtonElement>('.now-playing-view__artist-info--follow-btn')!;
    follow.click();
    fixture.detectChanges();
    expect(follow.textContent).toContain('Unfollow');
    expect(el.querySelector('.now-playing-view__credits--follow-btn')?.textContent).toContain('Unfollow');
    http.expectOne((req) => req.method === 'PUT' && req.url === '/api/v1/me/following/artists/desh').flush(null);
    expect(el.querySelector('.now-playing-view__artist-info--description')).toBeNull();
  });

  async function playing(ctx: ReturnType<typeof setup>) {
    await ctx.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    TestBed.tick();
    for (const req of ctx.http.match('/api/v1/albums/a1')) req.flush(albumDto('a1'));
    ctx.http.expectOne('/api/v1/artists/desh').flush({ ...artistDto('desh', 'DESH'), bio: null, banner: null, gallery: [] });
    ctx.http.expectOne('/api/v1/me/playback/queue').flush({ currentTrack: null, tracksInQueue: [] });
    await ctx.render();
  }

  it('copies a link to the song (its album) and says so', async () => {
    const ctx = setup();
    await playing(ctx);
    const writeText = vi.fn(async () => undefined);
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });

    ctx.el.querySelector<HTMLButtonElement>('.now-playing-view__track--copy-link-btn')!.click();
    await Promise.resolve();
    expect(writeText).toHaveBeenCalledWith(`${location.origin}/album/a1`);
    expect(TestBed.inject(ToastService).current()?.text).toBe('Link copied to clipboard');
    delete (navigator as { clipboard?: unknown }).clipboard;
  });

  it('expands to the full screen player and opens the song menu', async () => {
    const ctx = setup();
    await playing(ctx);
    ctx.el.querySelector<HTMLButtonElement>('.now-playing-view__header--expand-btn')!.click();
    expect(TestBed.inject(LayoutStore).fullScreenPlayer()).toBe(true);

    const more = ctx.el.querySelector<HTMLButtonElement>('.now-playing-view__header--more-btn')!;
    expect(more.title).toBe('More options for Song t1');
    more.click();
    ctx.fixture.detectChanges();
    expect(document.querySelector('.menu')?.textContent).toContain('Add to queue');
  });

  it("doesn't offer a song menu before anything plays", () => {
    const { el } = setup();
    expect(el.querySelector('.now-playing-view__header--more-btn')).toBeNull();
  });
});
