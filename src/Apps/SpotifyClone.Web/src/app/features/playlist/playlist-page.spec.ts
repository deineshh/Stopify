import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { PlaylistPage } from './playlist-page';
import { PlaylistEditor } from '@data/services/playlist-editor.service';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { albumDto, trackDto } from '../../testing/catalog.fixtures';
import { flushLibrary, flushAnyLibrary } from '../../testing/library.fixtures';

const details = (
  ownerId: string,
  tracks: { id: string; position: number }[] = [],
  collaborators: { id: string; name: string; avatarImageId: string | null }[] = [],
) => ({
  id: 'p1',
  name: 'Road trip',
  description: 'Long drives',
  ownerId,
  ownerName: 'Somebody',
  isPublic: false,
  customCoverImageId: null,
  generatedCoverImageIds: [],
  collaborators,
  tracks,
});

describe('PlaylistPage', () => {
  async function setup(
    ownerId = 'u1',
    tracks: { id: string; position: number }[] = [],
    collaborators: { id: string; name: string; avatarImageId: string | null }[] = [],
  ) {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PlaylistPage);
    fixture.componentRef.setInput('id', 'p1');
    fixture.detectChanges();
    await settle();
    flushAnyLibrary(http);
    http.expectOne('/api/v1/playlists/p1').flush(details(ownerId, tracks, collaborators));
    await settle();
    flushTracks(http, tracks.map((track) => track.id));
    await settle();
    fixture.detectChanges();
    return { fixture, http, el: fixture.nativeElement as HTMLElement };
  }

  /** Answers the request for the songs; ids starting with "gone" are missing like deleted songs. */
  function flushTracks(http: HttpTestingController, ids: string[]) {
    if (ids.length) {
      const req = http.expectOne((r) => r.url === '/api/v1/tracks/batch');
      expect(req.request.params.getAll('ids')).toEqual(ids);
      req.flush(ids.filter((id) => !id.startsWith('gone')).map((id) => trackDto(id, 'a1', { title: `Song ${id}` })));
    }
  }

  async function flushAlbum(http: HttpTestingController) {
    await settle();
    for (const req of http.match('/api/v1/albums/a1')) req.flush(albumDto('a1', 'BAKPAKK'));
    await settle();
  }

  const rowTitles = (el: HTMLElement) =>
    [...el.querySelectorAll('.track-table__track--title-span')].map((title) => title.textContent?.trim());

  async function settle() {
    TestBed.inject(ApplicationRef).tick();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.inject(ApplicationRef).tick();
  }

  afterEach(() => {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  it('lets the owner edit the details from the title', async () => {
    const { el } = await setup();
    const title = el.querySelector<HTMLButtonElement>('.playlist-page__info-section--title-btn');
    expect(title?.textContent?.trim()).toBe('Road trip');
    title!.click();
    await settle();
    expect(document.querySelector<HTMLInputElement>('.dialog__input[name="name"]')?.value).toBe('Road trip');
  });

  it('gives the owner a playlist menu on "…"', async () => {
    const { el } = await setup();
    el.querySelector<HTMLButtonElement>('.playlist-page__main-section--more-options-btn')!.click();
    await settle();
    const labels = [...document.querySelectorAll('.cdk-overlay-container .menu .menu__label')].map((l) => l.textContent?.trim());
    expect(labels).toEqual(['Add to queue', 'Add to other playlist', 'Download', 'Edit details', 'Make public', 'Copy link', 'Delete']);
  });

  it("doesn't offer editing on someone else's playlist", async () => {
    const { el } = await setup('someone-else');
    expect(el.querySelector('.playlist-page__info-section--title-btn')).toBeNull();
    expect(el.querySelector('.playlist-page__info-section--title')?.textContent?.trim()).toBe('Road trip');
    expect(el.querySelector('.playlist-page__info-section--author-anchor')?.getAttribute('href')).toBe('/user/someone-else');
    el.querySelector<HTMLButtonElement>('.playlist-page__main-section--more-options-btn')!.click();
    await settle();
    const labels = [...document.querySelectorAll('.cdk-overlay-container .menu .menu__label')].map((l) => l.textContent?.trim());
    expect(labels).toEqual(['Save to Your Library', 'Add to queue', 'Add to other playlist', 'Download', 'Copy link']);
  });

  it("names the owner of someone else's playlist and saves it to the library", async () => {
    const { el, http, fixture } = await setup('someone-else');
    expect(el.querySelector('.playlist-page__info-section')?.textContent).toContain('Somebody');
    const save = el.querySelector<HTMLButtonElement>('.playlist-page__main-section--save-btn')!;
    expect(save.getAttribute('aria-pressed')).toBe('false');

    save.click();
    fixture.detectChanges();
    expect(save.getAttribute('aria-pressed')).toBe('true');
    http.expectOne((r) => r.method === 'PUT' && r.url === '/api/v1/me/playlists/saved/p1').flush(null);
  });

  it("doesn't offer to save your own playlists or ones you collaborate on", async () => {
    const { el } = await setup();
    expect(el.querySelector('.playlist-page__main-section--save-btn')).toBeNull();

    TestBed.resetTestingModule();
    const shared = await setup('someone-else', [], [{ id: 'u1', name: 'Aqua Studios', avatarImageId: null }]);
    expect(shared.el.querySelector('.playlist-page__main-section--save-btn')).toBeNull();
  });

  it('reloads in place when a song is added from anywhere', async () => {
    const { el, http, fixture } = await setup();
    expect(el.querySelector('.playlist-page__empty-title')?.textContent).toContain("doesn't have any songs yet");

    TestBed.inject(PlaylistEditor).addTrack({ id: 'p1', name: 'Road trip' }, 't1').subscribe();
    http.expectOne('/api/v1/playlists/p1/tracks').flush(null);
    await settle();
    fixture.detectChanges();
    // Still showing the playlist (no loading state) while it reloads.
    expect(el.querySelector('app-page-state')).toBeNull();
    flushLibrary(http);
    http.expectOne('/api/v1/playlists/p1').flush(details('u1', [{ id: 't1', position: 1 }]));
    await settle();
    flushTracks(http, ['t1']);
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1', 'BAKPAKK'));
    await settle();
    fixture.detectChanges();
    expect(el.querySelectorAll('.track-table__track').length).toBe(1);
  });

  it('shows a move at once, sends it with the index in the full list and reloads afterwards', async () => {
    const tracks = [
      { id: 'gone', position: 1 },
      { id: 't1', position: 2 },
      { id: 't2', position: 3 },
      { id: 't3', position: 4 },
    ];
    const { el, http, fixture } = await setup('u1', tracks);
    await flushAlbum(http);
    fixture.detectChanges();
    expect(rowTitles(el)).toEqual(['Song t1', 'Song t2', 'Song t3']);

    // Move up on the last row.
    el.querySelectorAll<HTMLButtonElement>('.track-table__track--more-btn')[2].click();
    await settle();
    const moveUp = [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container .menu__item')].find(
      (button) => button.textContent?.includes('Move up'),
    )!;
    moveUp.click();
    await settle();
    fixture.detectChanges();
    expect(rowTitles(el)).toEqual(['Song t1', 'Song t3', 'Song t2']);

    // The hidden song keeps its place, so t3 lands at index 2 of [gone, t1, t2]: before t2.
    const move = http.expectOne('/api/v1/playlists/p1/tracks/t3/move');
    expect(move.request.body).toEqual({ targetPositionIndex: 2 });
    move.flush(null);
    await settle();

    // Then it reloads, keeping the new order on screen meanwhile.
    flushLibrary(http);
    const reordered = [tracks[0], tracks[1], tracks[3], tracks[2]].map((track, index) => ({ id: track.id, position: index }));
    http.expectOne('/api/v1/playlists/p1').flush(details('u1', reordered));
    fixture.detectChanges();
    expect(rowTitles(el)).toEqual(['Song t1', 'Song t3', 'Song t2']);
    await settle();
    flushTracks(http, reordered.map((track) => track.id));
    await flushAlbum(http);
    fixture.detectChanges();
    expect(rowTitles(el)).toEqual(['Song t1', 'Song t3', 'Song t2']);
  });

  it("doesn't let others reorder", async () => {
    const { el, http, fixture } = await setup('someone-else', [
      { id: 't1', position: 1 },
      { id: 't2', position: 2 },
    ]);
    await flushAlbum(http);
    fixture.detectChanges();
    el.querySelector<HTMLButtonElement>('.track-table__track--more-btn')!.click();
    await settle();
    const labels = [...document.querySelectorAll('.cdk-overlay-container .menu__label')].map((l) => l.textContent?.trim());
    expect(labels).not.toContain('Move down');
  });

  it('lets a collaborator reorder and remove songs, and names the collaborators', async () => {
    const { el, http, fixture } = await setup(
      'u2',
      [
        { id: 't1', position: 1 },
        { id: 't2', position: 2 },
      ],
      [
        { id: 'u3', name: 'Bence', avatarImageId: null },
        { id: 'u1', name: 'Aqua Studios', avatarImageId: null },
      ],
    );
    await flushAlbum(http);
    fixture.detectChanges();
    expect(el.querySelector('.playlist-page__info-section--title-btn')).toBeNull();
    expect(el.textContent).toContain('with Bence and You');

    el.querySelector<HTMLButtonElement>('.track-table__track--more-btn')!.click();
    await settle();
    const labels = [...document.querySelectorAll('.cdk-overlay-container .menu__label')].map((l) => l.textContent?.trim());
    expect(labels).toContain('Remove from this playlist');
    expect(labels).toContain('Move down');
    // Inviting people stays with the owner.
    expect(el.querySelector('.playlist-page__main-section--invite-btn')).toBeNull();
  });

  it('opens Invite collaborators for the owner', async () => {
    const { el } = await setup('u1', [], [{ id: 'u3', name: 'Bence', avatarImageId: null }]);
    el.querySelector<HTMLButtonElement>('.playlist-page__main-section--invite-btn')!.click();
    await settle();
    // The dialog is loaded with import() on first use, which whenStable() doesn't wait for.
    await vi.waitFor(() =>
      expect([...document.querySelectorAll('.collaborators__name')].map((n) => n.textContent?.trim())).toEqual(['Bence']),
    );
  });
});
