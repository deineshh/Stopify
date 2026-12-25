import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { HomePage } from './home-page';
import { provideTestDefaults } from '../../testing/test-providers';
import { resetAppearance } from '../../testing/appearance.fixtures';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { mixDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary, flushLikedSongsLookup, isOwnPlaylistsRequest } from '../../testing/library.fixtures';
import { AppearanceStore } from '@core/appearance/appearance.store';

const album = (id: string) => ({
  id,
  title: `Album ${id}`,
  releaseDateUtc: null,
  status: 'published',
  type: 'album',
  cover: null,
  mainArtists: [{ id: 'desh', name: 'DESH', status: 'Verified', ownerId: null, avatar: null }],
});
const playlist = (id: string) => ({
  id,
  name: `Mine ${id}`,
  description: null,
  isPublic: false,
  ownerId: 'u1',
  customCover: null,
  generatedCoverImageIds: [],
});

describe('HomePage', () => {
  beforeEach(resetAppearance);
  afterEach(resetAppearance);

  function setup() {
    const auth = mockAuthStore();
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const render = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { fixture, http, el, auth, render };
  }

  /** The shelves and the guest shortcuts both read /albums. */
  function flushFeed(http: HttpTestingController, albums = [album('a1')]) {
    for (const req of http.match((r) => r.url === '/api/v1/albums')) req.flush(albums);
    http.expectOne((r) => r.url === '/api/v1/artists/popular').flush([]);
    http.expectOne((r) => r.url === '/api/v1/artists').flush([]);
    http.expectOne((r) => r.url === '/api/v1/playlists').flush([]);
  }

  it('shows a loading skeleton, then album shelves and album shortcuts for guests', async () => {
    const { http, el, render } = setup();
    expect(el.querySelector('.home-page__loading')).toBeTruthy();

    flushFeed(http);
    await render();

    expect(el.querySelector('.home-page__loading')).toBeNull();
    expect(el.textContent).toContain('New releases');
    expect(el.querySelector('.home-page__recently-played-item a')?.getAttribute('href')).toBe('/album/a1');
  });

  /** Signs in and answers what Home asks for a user: their history, playlists, Liked Songs and playback session. */
  async function signIn(
    { http, auth, render }: ReturnType<typeof setup>,
    history: object[],
    likedSongs: object | null = null,
    mixes: object[] = [],
  ) {
    auth.mock.signIn();
    // Not whenStable(): an unanswered request keeps the app unstable.
    TestBed.tick();
    http.match('/api/v1/me/playback').forEach((req) => req.flush(null));
    flushLikedSongsLookup(http, likedSongs);
    http.match((r) => r.url === '/api/v1/me/playback/history').forEach((req) => req.flush(history));
    http.expectOne('/api/v1/me/mixes').flush(mixes);
    http.match((r) => r.url === '/api/v1/me/recommendations/albums').forEach((req) => req.flush([album('a5')]));
    // For Home and for the cards' menus.
    http.match(isOwnPlaylistsRequest).forEach((req) => req.flush([playlist('p1')]));
    flushAnyLibrary(http);
    if (likedSongs) {
      // Knowing the playlist loads its songs, which starts Your Library.
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
      http.match((r) => r.url.startsWith('/api/v1/playlists/')).forEach((req) => req.flush({ tracks: [] }));
      flushAnyLibrary(http);
    }
    await render();
  }

  const played = (item: { album?: object; playlist?: object }) => ({
    contextType: item.album ? 'album' : 'playlist',
    playedAtUtc: '2026-12-24T10:00:00Z',
    album: null,
    playlist: null,
    ...item,
  });

  it('swaps the shortcuts for the user’s playlists after signing in', async () => {
    const page = setup();
    flushFeed(page.http);
    await page.render();
    await signIn(page, []);

    const shortcut = page.el.querySelector('.home-page__recently-played-item a');
    expect(shortcut?.getAttribute('href')).toBe('/playlist/p1');
    expect(page.el.textContent).toContain('Mine p1');
    expect(page.el.textContent).not.toContain('Recently played');
  });

  it('starts with what the user played last, named the way the skin names it', async () => {
    const page = setup();
    flushFeed(page.http);
    await page.render();
    await signIn(page, [played({ album: album('a9') })]);

    const titles = () => [...page.el.querySelectorAll('.track-group__header-group--title-text')].map((title) => title.textContent?.trim());
    expect(titles()).toEqual(['Recently played', 'New releases']);
    const shortcuts = [...page.el.querySelectorAll('.home-page__recently-played-item a')].map((link) => link.getAttribute('href'));
    expect(shortcuts).toEqual(['/album/a9', '/playlist/p1']);

    TestBed.inject(AppearanceStore).setSkin('youtune');
    page.fixture.detectChanges();
    expect(titles()[0]).toBe('Listen again');
  });

  it('shows the mixes made for the user first, and albums they might like', async () => {
    const page = setup();
    flushFeed(page.http);
    await page.render();
    await signIn(page, [played({ album: album('a9') })], null, [mixDto('m1'), mixDto('m2', 'OnRepeat')]);

    const titles = () => [...page.el.querySelectorAll('.track-group__header-group--title-text')].map((title) => title.textContent?.trim());
    expect(titles()).toEqual([TEST_USER.displayName, 'Recently played', 'Albums you might like', 'New releases']);
    expect(page.el.querySelector('.track-group__header-group--title-top-text')?.textContent).toBe('Made for');
    const labels = () => [...page.el.querySelectorAll('app-cover-label')].map((label) => label.textContent);
    expect(labels()).toEqual(['Daily Mix 1', 'On Repeat']);
    expect(page.el.querySelector('.track-item__card-link')?.getAttribute('href')).toBe('/mix/m1');

    TestBed.inject(AppearanceStore).setSkin('youtune');
    page.fixture.detectChanges();
    expect(titles()[0]).toBe('Mixed for you');
    expect(labels()).toEqual(['My Mix 1', 'Replay Mix']);
  });

  it('gives Liked Songs its own cover', async () => {
    const page = setup();
    flushFeed(page.http);
    await page.render();
    await signIn(page, [played({ playlist: playlist('liked') })], playlist('liked'));

    const cover = page.el.querySelector('.home-page__recently-played-item--cover');
    expect(cover?.getAttribute('src')).toBe('/assets/images/liked-songs.svg');
  });

  it('shows an empty message for podcasts and a retry when nothing loaded', async () => {
    const { http, el, render } = setup();
    flushFeed(http, []);
    await render();

    expect(el.querySelector('.home-page__empty-title')?.textContent).toContain('Nothing to show yet');
    el.querySelector<HTMLButtonElement>('.home-page__empty-btn')!.click();
    TestBed.tick();
    flushFeed(http, [album('a1')]);
    await render();
    expect(el.querySelector('.home-page__empty')).toBeNull();

    const podcasts = [...el.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.trim() === 'Podcasts')!;
    podcasts.click();
    await render();
    expect(el.querySelector('.home-page__empty-title')?.textContent).toContain('No podcasts yet');
    expect(el.querySelector('.home-page__recently-played-section')).toBeNull();
  });
});
