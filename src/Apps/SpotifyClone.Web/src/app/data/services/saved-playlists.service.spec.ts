import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { SavedPlaylists } from './saved-playlists.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { flushLibraryEntries } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

/** What it does with clicks is tested with `SavedAlbums`: both are `LibraryEntries`. */
describe('SavedPlaylists', () => {
  const playlist = (extra: object = {}) => ({
    id: 'p1',
    name: 'Focus',
    description: null,
    isPublic: true,
    ownerId: 'u2',
    customCover: null,
    generatedCoverImageIds: ['g1', 'g2'],
    ...extra,
  });

  it('lists the playlists the user saved, saves and removes them', async () => {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider] });
    const service = TestBed.inject(SavedPlaylists);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    flushLibraryEntries(http, [], [], [playlist(), playlist({ id: 'p2', generatedCoverImageIds: [], customCover: { imageId: 'c1' } })]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.items()).toEqual([
      {
        id: 'p1',
        title: 'Focus',
        kind: 'playlist',
        cover: '/images/g1/image.webp',
        addedAt: Date.UTC(2026, 11, 24, 10),
        link: ['/playlist', 'p1'],
        saved: true,
      },
      expect.objectContaining({ id: 'p2', cover: '/images/c1/image.webp' }),
    ]);

    service.toggle({ id: 'p1' });
    http.expectOne((req) => req.method === 'DELETE' && req.url === '/api/v1/me/playlists/saved/p1').flush(null);
    service.toggle({ id: 'p3' });
    http.expectOne((req) => req.method === 'PUT' && req.url === '/api/v1/me/playlists/saved/p3').flush(null);
    expect([service.has('p1'), service.has('p3')]).toEqual([false, true]);
  });
});
