import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { HttpTestingController } from '@angular/common/http/testing';
import { ToastService } from '@core/notifications/toast.service';
import { SavedAlbums } from './saved-albums.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { albumDto, artistDto } from '../../testing/catalog.fixtures';
import { isSavedAlbumsRequest } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('SavedAlbums', () => {
  function setup(status: 'anonymous' | 'authenticated' = 'authenticated') {
    const auth = mockAuthStore(status);
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const service = TestBed.inject(SavedAlbums);
    const http = TestBed.inject(HttpTestingController);
    const settle = () => TestBed.inject(ApplicationRef).whenStable();
    /** Answers the pending load of the list. */
    const load = async (...albums: object[]) => {
      TestBed.tick();
      http.expectOne(isSavedAlbumsRequest).flush(albums.map((album) => ({ album, savedAtUtc: '2026-12-24T10:00:00Z' })));
      await settle();
    };
    const change = (method: 'PUT' | 'DELETE', id: string) =>
      http.expectOne((req) => req.method === method && req.url === `/api/v1/me/albums/${id}`);
    const toast = () => TestBed.inject(ToastService).current()?.text;
    return { service, http, auth, settle, load, change, toast };
  }

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('loads every page of the saved albums', async () => {
    const { service, http, settle } = setup();
    TestBed.tick();
    const album = { ...albumDto('a1', 'BAKPAKK'), type: 'single', mainArtists: [artistDto('desh', 'DESH')] };
    http
      .expectOne((req) => isSavedAlbumsRequest(req) && req.params.get('page') === '1')
      .flush([{ album, savedAtUtc: '2026-12-24T10:00:00Z' }], {
        headers: { 'X-Pagination': JSON.stringify({ page: 1, pageSize: 50, hasNextPage: true, totalCount: 51 }) },
      });
    http
      .expectOne((req) => isSavedAlbumsRequest(req) && req.params.get('page') === '2')
      .flush([{ album: albumDto('a2', 'Older one'), savedAtUtc: '2026-12-01T10:00:00Z' }]);
    await settle();

    expect(service.items()).toEqual([
      {
        id: 'a1',
        title: 'BAKPAKK',
        kind: 'album',
        albumType: 'Single',
        cover: '/images/cover-a1/image.webp',
        addedAt: Date.UTC(2026, 11, 24, 10),
        subtitle: 'DESH',
        link: ['/album', 'a1'],
      },
      expect.objectContaining({ id: 'a2', albumType: 'Album', subtitle: undefined }),
    ]);
    expect(service.has('a1')).toBe(true);
    expect(service.has('a3')).toBe(false);
  });

  it('shows a saved album at once and lists it after the API took it', async () => {
    const { service, load, change, toast } = setup();
    await load();
    service.toggle({ id: 'a1' });
    expect(service.has('a1')).toBe(true);
    change('PUT', 'a1').flush(null);
    expect(toast()).toBe('Added to Your Library.');
    await load(albumDto('a1'));
    expect(service.items().map((item) => item.id)).toEqual(['a1']);
  });

  it('takes a removed album off the list at once', async () => {
    const { service, load, change, toast } = setup();
    await load(albumDto('a1'), albumDto('a2'));
    service.toggle({ id: 'a1' });
    expect(service.items().map((item) => item.id)).toEqual(['a2']);
    change('DELETE', 'a1').flush(null);
    expect(toast()).toBe('Removed from Your Library.');
    await load(albumDto('a2'));
    expect(service.has('a1')).toBe(false);
  });

  it('puts the album back and says so when the API refuses', async () => {
    const { service, load, change, toast } = setup();
    await load(albumDto('a1'));
    service.toggle({ id: 'a1' });
    change('DELETE', 'a1').flush(null, { status: 500, statusText: 'Server Error' });
    expect(service.items().map((item) => item.id)).toEqual(['a1']);
    expect(toast()).toBe("Couldn't update Your Library. Try again.");
    await load(albumDto('a1'));

    service.toggle({ id: 'a1' });
    change('DELETE', 'a1').error(new ProgressEvent('error'));
    expect(toast()).toBe("Couldn't reach Stopify. Check your connection.");
    await load(albumDto('a1'));
    expect(service.has('a1')).toBe(true);
  });

  it('sends quick clicks in order and loads the list once, after the last one', async () => {
    const { service, http, load, change } = setup();
    await load();
    service.toggle({ id: 'a1' });
    service.toggle({ id: 'a2' });
    service.toggle({ id: 'a1' });
    expect([service.has('a1'), service.has('a2')]).toEqual([false, true]);

    change('PUT', 'a1').flush(null);
    TestBed.tick();
    http.expectNone(isSavedAlbumsRequest);
    change('PUT', 'a2').flush(null);
    change('DELETE', 'a1').flush(null);
    await load(albumDto('a2'));
    expect(service.items().map((item) => item.id)).toEqual(['a2']);
  });

  it('keeps a click that lands while the list is loading', async () => {
    const { service, http, load, change } = setup();
    TestBed.tick();
    const outdated = http.expectOne(isSavedAlbumsRequest);
    service.toggle({ id: 'a1' });
    TestBed.tick();
    outdated.flush([]);
    TestBed.tick();
    expect(service.has('a1')).toBe(true);
    change('PUT', 'a1').flush(null);
    await load(albumDto('a1'));
    expect(service.has('a1')).toBe(true);
  });

  it('sends guests to log in', () => {
    const { service } = setup('anonymous');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    service.toggle({ id: 'a1' });
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { redirect: '/' } });
    expect(service.has('a1')).toBe(false);
  });

  it('drops the list on sign-out', async () => {
    const { service, auth, load } = setup();
    await load(albumDto('a1'));
    auth.mock.logout();
    TestBed.tick();
    expect(service.items()).toEqual([]);
    expect(service.has('a1')).toBe(false);
  });
});
