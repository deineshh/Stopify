import { ApplicationRef, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { CdkContextMenuTrigger } from '@angular/cdk/menu';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { ToastService } from '@core/notifications/toast.service';
import { CollectionRef } from '@data/models/collection.models';
import { PlayerService } from '@data/services/player.service';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { CollectionMenu } from './collection-menu';
import { resetAppearance } from '../../../testing/appearance.fixtures';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { albumDto, artistDto, trackDto } from '../../../testing/catalog.fixtures';
import { flushLibrary, flushLibraryEntries } from '../../../testing/library.fixtures';
import { provideTestDefaults } from '../../../testing/test-providers';

@Component({
  imports: [CdkContextMenuTrigger, CollectionMenu],
  template: `
    <p [cdkContextMenuTriggerFor]="menu.template()" [cdkContextMenuTriggerData]="{ $implicit: ref }">Right-click me</p>
    <app-collection-menu #menu />
  `,
})
class Host {
  readonly ref = signal<CollectionRef | null>(null);
}

const ALBUM: CollectionRef = {
  kind: 'album',
  id: 'a1',
  name: 'BAKPAKK',
  artists: [
    { id: 'desh', name: 'DESH' },
    { id: 'yf', name: 'Young Fly' },
  ],
};
const playlist = (id: string, name: string, ownerId = 'u1') => ({
  id,
  name,
  description: null,
  isPublic: false,
  ownerId,
  customCover: null,
  generatedCoverImageIds: [],
});

describe('CollectionMenu', () => {
  beforeEach(resetAppearance);
  afterEach(() => {
    resetAppearance();
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  async function settle() {
    TestBed.inject(ApplicationRef).tick();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.inject(ApplicationRef).tick();
  }

  async function open(ref: CollectionRef, status: 'anonymous' | 'authenticated' = 'authenticated') {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore(status).provider] });
    const http = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.ref.set(ref);
    await settle();
    if (status === 'authenticated') {
      http.match('/api/v1/me/playback').forEach((req) => req.flush(null));
      flushLibraryEntries(http, [artistDto('desh', 'DESH')]);
      flushLibrary(http, [playlist('p1', 'Road trip'), playlist('p2', 'Gym')]);
    }
    await settle();
    const target = (fixture.nativeElement as HTMLElement).querySelector('p')!;
    target.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true, clientX: 5, clientY: 5 }));
    await settle();
    return { http, navigate, player: TestBed.inject(PlayerService) };
  }

  const menus = () => [...document.querySelectorAll<HTMLElement>('.cdk-overlay-container .menu')];
  const labels = (menu = menus()[0]) => [...menu.querySelectorAll('.menu__label')].map((label) => label.textContent?.trim());
  const click = async (label: string, menu = menus()[0]) => {
    [...menu.querySelectorAll<HTMLButtonElement>('.menu__item')]
      .find((item) => item.querySelector('.menu__label')?.textContent?.trim() === label)!
      .click();
    await settle();
  };

  it('has what fits an album', async () => {
    const { http, player } = await open(ALBUM);
    expect(labels()).toEqual([
      'Save to Your Library',
      'Add to queue',
      'Add to playlist',
      'Download',
      'Go to radio',
      'Go to artist',
      'Copy link',
    ]);
    const queue = vi.spyOn(player, 'addAllToQueue').mockImplementation(() => undefined);
    await click('Add to queue');
    expect(queue).toHaveBeenCalledWith(ALBUM);
    http.expectNone((req) => req.method !== 'GET');
  });

  it('lets the user pick one of several artists', async () => {
    const { navigate } = await open(ALBUM);
    await click('Go to artist');
    expect(labels(menus()[1])).toEqual(['DESH', 'Young Fly']);
    await click('Young Fly', menus()[1]);
    expect(navigate).toHaveBeenCalledWith(['/artist', 'yf']);
  });

  it('adds all the songs to a playlist', async () => {
    const { http } = await open(ALBUM);
    const add = vi.spyOn(TestBed.inject(PlaylistEditor), 'addTracks');
    await click('Add to playlist');
    expect(labels(menus()[1])).toEqual(['New playlist', 'Road trip', 'Gym']);
    await click('Gym', menus()[1]);
    http.expectOne('/api/v1/albums/a1').flush({ ...albumDto('a1'), tracks: [{ id: 't1' }, { id: 't2', status: 'draft' }, { id: 't3' }] });
    expect(add).toHaveBeenCalledWith({ id: 'p2', name: 'Gym' }, ['t1', 't3']);
  });

  it('uses the words of the skin for artists', async () => {
    TestBed.configureTestingModule({ providers: provideTestDefaults() });
    TestBed.inject(AppearanceStore).setSkin('youtune');
    TestBed.resetTestingModule();
    await open({ kind: 'artist', id: 'desh', name: 'DESH' });
    expect(labels()).toEqual(['Unsubscribe', 'Start radio', 'Copy link']);
  });

  it("starts the radio of an artist's most popular song", async () => {
    const { http, player } = await open({ kind: 'artist', id: 'yf', name: 'Young Fly' });
    const play = vi.spyOn(player, 'play').mockImplementation(() => undefined);
    expect(labels()[0]).toBe('Follow');
    await click('Go to radio');
    http.expectOne((req) => req.url === '/api/v1/artists/yf/top-tracks').flush([trackDto('t5'), trackDto('t6')]);
    expect(play).toHaveBeenCalledWith({ kind: 'radio', id: 't5' });
  });

  it("doesn't offer to add a playlist to itself, or to share a mix", async () => {
    await open({ kind: 'playlist', id: 'p1', name: 'Road trip' });
    await click('Add to other playlist');
    expect(labels(menus()[1])).toEqual(['New playlist', 'Gym']);

    TestBed.resetTestingModule();
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
    await open({ kind: 'mix', id: 'm1', name: 'Daily Mix 1' });
    expect(labels()).toEqual(['Add to queue', 'Add to playlist']);
  });

  it('copies the link', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });
    await open(ALBUM);
    await click('Copy link');
    expect(writeText).toHaveBeenCalledWith(`${location.origin}/album/a1`);
    expect(TestBed.inject(ToastService).current()?.text).toBe('Link copied to clipboard');
    delete (navigator as { clipboard?: unknown }).clipboard;
  });

  it('sends guests to log in', async () => {
    const { navigate } = await open(ALBUM, 'anonymous');
    await click('Add to playlist');
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { redirect: '/' } });
  });
});
