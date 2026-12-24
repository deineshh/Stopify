import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { FollowedArtists } from './followed-artists.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { artistDto } from '../../testing/catalog.fixtures';
import { flushLibraryEntries } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

// What it shares with the saved albums is tested in saved-albums.service.spec.ts.
describe('FollowedArtists', () => {
  it('lists the artists the user follows, follows and unfollows', async () => {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider] });
    const service = TestBed.inject(FollowedArtists);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    flushLibraryEntries(http, [artistDto('desh', 'DESH')]);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(service.items()).toEqual([
      { id: 'desh', title: 'DESH', kind: 'artist', cover: undefined, addedAt: Date.UTC(2026, 11, 24, 10), link: ['/artist', 'desh'] },
    ]);

    service.toggle({ id: 'desh' });
    service.toggle({ id: 'yf' });
    http.expectOne((req) => req.method === 'DELETE' && req.url === '/api/v1/me/following/artists/desh').flush(null);
    http.expectOne((req) => req.method === 'PUT' && req.url === '/api/v1/me/following/artists/yf').flush(null);
    expect([service.has('desh'), service.has('yf')]).toEqual([false, true]);
  });
});
