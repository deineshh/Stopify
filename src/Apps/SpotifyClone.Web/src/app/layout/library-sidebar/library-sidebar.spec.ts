import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { HttpTestingController } from '@angular/common/http/testing';
import { LibrarySidebar } from './library-sidebar';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { albumDto, artistDto } from '../../testing/catalog.fixtures';
import {
  flushLibrary,
  flushLibraryEntries,
  flushLikedSongsLookup,
  isCollaborativePlaylistsRequest,
  isOwnPlaylistsRequest,
} from '../../testing/library.fixtures';
import { PlayerService } from '@data/services/player.service';

const playlist = (id: string, name: string) => ({
  id,
  name,
  description: null,
  isPublic: false,
  ownerId: 'u1',
  customCover: null,
  generatedCoverImageIds: [],
});

describe('LibrarySidebar', () => {
  function setup(status: 'anonymous' | 'authenticated', user = TEST_USER) {
    const auth = mockAuthStore(status, user);
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(LibrarySidebar);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const render = async () => {
      flushLikedSongsLookup(http);
      flushLibraryEntries(http);
      // The player restoring its session (the rows have play buttons).
      http.match('/api/v1/me/playback').forEach((req) => req.flush(null));
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { el, http, render, fixture };
  }

  it('invites signed-out visitors to log in', () => {
    const { el, http } = setup('anonymous');
    expect(el.querySelector('.left-sidebar__guest-card')).toBeTruthy();
    expect(el.querySelector('.left-sidebar__guest-btn')?.getAttribute('href')).toBe('/login?redirect=%2Fcollection');
    expect(el.querySelector('.left-sidebar__main-item')).toBeNull();
    expect(el.querySelector('.left-sidebar__filter-btns')).toBeNull();
    http.expectNone('/api/v1/me/playlists');
  });

  it("shows a skeleton, then the user's playlists linking to their pages", async () => {
    const { el, http, render } = setup('authenticated');
    expect(el.querySelectorAll('.left-sidebar__skeleton').length).toBe(3);

    flushLibrary(http, [playlist('p1', 'Road trip'), playlist('p2', 'Night drive')]);
    await render();

    const items = el.querySelectorAll('.left-sidebar__main-item');
    expect(items.length).toBe(2);
    const link = items[0].querySelector('a');
    expect(link?.getAttribute('href')).toBe('/playlist/p1');
    expect(link?.getAttribute('aria-label')).toBe('Road trip, Playlist, Aqua Studios');
    expect(items[0].querySelector('.left-sidebar__main-item--description')?.textContent).toContain('Playlist • Aqua Studios');
    expect(el.querySelector('.left-sidebar__filter-btns')).toBeTruthy();
  });

  it('shows followed artists with a round picture and saved albums with their artists', async () => {
    const { el, http, render } = setup('authenticated');
    const album = { ...albumDto('a1', 'BAKPAKK'), type: 'extended_play', mainArtists: [artistDto('desh', 'DESH'), artistDto('yf', 'Young Fly')] };
    flushLibraryEntries(http, [artistDto('desh', 'DESH')], [album]);
    flushLibrary(http);
    await render();

    const [artistRow, albumRow] = el.querySelectorAll<HTMLElement>('.left-sidebar__main-item');
    expect(artistRow.querySelector('a')?.getAttribute('href')).toBe('/artist/desh');
    expect(artistRow.querySelector('a')?.getAttribute('aria-label')).toBe('DESH, Artist');
    expect(artistRow.querySelector('.left-sidebar__main-item--img-group')?.classList).toContain('circle');
    expect(albumRow.querySelector('a')?.getAttribute('href')).toBe('/album/a1');
    expect(albumRow.querySelector('a')?.getAttribute('aria-label')).toBe('BAKPAKK, EP, DESH, Young Fly');
    expect(albumRow.querySelector('.left-sidebar__main-item--img-group')?.classList).not.toContain('circle');
  });

  it('unfollows an artist and removes an album from their menus', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibraryEntries(http, [artistDto('desh', 'DESH')], [albumDto('a1', 'BAKPAKK')]);
    flushLibrary(http);
    await render();

    const pick = async (row: number, label: string) => {
      const target = el.querySelectorAll<HTMLElement>('.left-sidebar__main-item')[row];
      target.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true, clientX: 5, clientY: 5 }));
      await settle();
      const items = [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container .menu__item')];
      expect(items[0].textContent?.trim()).toBe(label);
      items[0].click();
      await settle();
    };

    await pick(1, 'Remove from Your Library');
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/v1/me/albums/a1').flush(null);
    await settle();
    await pick(0, 'Unfollow');
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/v1/me/following/artists/desh').flush(null);
    await settle();
    await render();
    expect(el.querySelector('.left-sidebar__main-item')).toBeNull();
    clearOverlays();
  });

  it('removes a saved playlist from its menu', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibraryEntries(http, [], [], [{ ...playlist('p4', 'Focus'), ownerId: 'u3' }]);
    flushLibrary(http);
    await render();
    el.querySelector('.left-sidebar__main-item')!.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true }));
    await render();
    const remove = document.querySelector<HTMLButtonElement>('.cdk-overlay-container .menu__item')!;
    expect(remove.textContent?.trim()).toBe('Remove from Your Library');
    remove.click();
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/v1/me/playlists/saved/p4').flush(null);
  });

  it('plays a row from its play button', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibraryEntries(http, [], [albumDto('a1', 'BAKPAKK')]);
    flushLibrary(http);
    await render();
    const toggle = vi.spyOn(TestBed.inject(PlayerService), 'toggle').mockImplementation(() => undefined);

    const play = el.querySelector<HTMLButtonElement>('.left-sidebar__main-item--play-btn')!;
    expect(play.title).toBe('Play BAKPAKK');
    play.click();
    expect(toggle).toHaveBeenCalledWith({ kind: 'album', id: 'a1' });
  });

  it('sorts from its menu and opens the full page', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibrary(http, [playlist('p1', 'Road trip'), playlist('p2', 'Night drive')]);
    await render();
    const button = el.querySelector<HTMLButtonElement>('.left-sidebar__sort--btn')!;
    expect(button.textContent).toContain('Recents');

    button.click();
    await render();
    const options = [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container [role="menuitemradio"]')];
    expect(options.map((option) => option.textContent?.trim())).toEqual(['Recents', 'Alphabetical', 'Creator']);
    expect(options[0].getAttribute('aria-checked')).toBe('true');
    options[1].click();
    await render();
    expect(button.textContent).toContain('Alphabetical');
    expect(el.querySelector('.left-sidebar__main-item')?.getAttribute('title')).toBe('Night drive');
    localStorage.removeItem('stopify.librarySort');

    expect(el.querySelector('.left-sidebar__title-bar--expand-btn')?.getAttribute('href')).toBe('/collection');
  });

  it('invites a new user to create a playlist', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibrary(http);
    await render();
    expect(el.querySelector('#library-empty-title')?.textContent).toContain('Create your first playlist');
  });

  it('creates a playlist from the empty-library card and from Create', async () => {
    const { el, http, render } = setup('authenticated');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    flushLibrary(http);
    await render();

    el.querySelector<HTMLButtonElement>('.left-sidebar__guest-card .left-sidebar__guest-btn')!.click();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/v1/playlists').flush({ playlistId: 'new' });
    expect(navigate).toHaveBeenCalledWith(['/playlist', 'new']);
    await settle();
    flushLibrary(http, [playlist('new', 'My Playlist #1')]);

    el.querySelector<HTMLButtonElement>('.left-sidebar__title-bar--create-btn')!.click();
    await settle();
    const items = [...document.querySelectorAll<HTMLElement>('.cdk-overlay-container .menu .menu__item')];
    expect(items.map((item) => item.textContent?.trim())).toEqual(['Playlist']);
    items[0].click();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/v1/playlists').flush({ playlistId: 'new2' });
    expect(navigate).toHaveBeenCalledWith(['/playlist', 'new2']);
    await settle();
    flushLibrary(http);
    clearOverlays();
  });

  it('offers creators "Upload music" in the Create menu', async () => {
    const { el, http, render } = setup('authenticated', { ...TEST_USER, role: 'creator' });
    flushLibrary(http);
    await render();

    el.querySelector<HTMLButtonElement>('.left-sidebar__title-bar--create-btn')!.click();
    await settle();
    const labels = [...document.querySelectorAll('.cdk-overlay-container .menu .menu__label')].map((l) => l.textContent?.trim());
    expect(labels).toEqual(['Playlist', 'Upload music', 'Your uploads']);
    expect(document.querySelector('.cdk-overlay-container a.menu__item')?.getAttribute('href')).toBe('/upload');
    clearOverlays();
  });

  it('opens the menu of a playlist on right-click; only your own ones can be changed', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibrary(http, [playlist('p1', 'Road trip'), { ...playlist('p2', 'Shared mix'), ownerId: 'someone-else' }]);
    await render();
    const [own, shared] = el.querySelectorAll<HTMLElement>('.left-sidebar__main-item');

    const labels = async (row: HTMLElement) => {
      row.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true, clientX: 5, clientY: 5 }));
      await settle();
      return [...document.querySelectorAll('.cdk-overlay-container .menu .menu__label')].map((l) => l.textContent?.trim());
    };

    expect(await labels(shared)).toEqual(['Save to Your Library', 'Add to queue', 'Add to other playlist', 'Download', 'Copy link']);
    expect(await labels(own)).toEqual(['Add to queue', 'Add to other playlist', 'Download', 'Edit details', 'Make public', 'Copy link', 'Delete']);
    clearOverlays();
  });

  function clearOverlays() {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  }

  async function settle() {
    TestBed.inject(ApplicationRef).tick();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.inject(ApplicationRef).tick();
  }

  it('offers a retry when the library fails to load', async () => {
    const { el, http, render, fixture } = setup('authenticated');
    http.expectOne(isCollaborativePlaylistsRequest).flush([]);
    http.expectOne(isOwnPlaylistsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    await render();
    el.querySelector<HTMLButtonElement>('.left-sidebar__retry-btn')!.click();
    TestBed.tick();
    fixture.detectChanges();
    flushLibrary(http, [playlist('p1', 'Road trip')]);
    await render();
    expect(el.querySelectorAll('.left-sidebar__main-item').length).toBe(1);
  });

  it('shows the current visibility the next time the menu opens', async () => {
    const { el, http, render } = setup('authenticated');
    flushLibrary(http, [playlist('p1', 'Road trip')]);
    await render();
    const row = el.querySelector<HTMLElement>('.left-sidebar__main-item')!;
    const open = async () => {
      row.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true, clientX: 5, clientY: 5 }));
      await settle();
    };
    const item = (label: string) =>
      [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container .menu__item')].find(
        (button) => button.querySelector('.menu__label')?.textContent?.trim() === label,
      );

    await open();
    item('Make public')!.click();
    const req = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/v1/playlists/p1');
    expect(req.request.body.isPublic).toBe(true);
    req.flush(null);
    await settle();
    flushLibrary(http, [{ ...playlist('p1', 'Road trip'), isPublic: true }]);
    await render();

    // Same row, same trigger: the menu must not reuse what it was first opened with.
    await open();
    expect(item('Make private')).toBeTruthy();
    expect(item('Make public')).toBeUndefined();
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });
});
