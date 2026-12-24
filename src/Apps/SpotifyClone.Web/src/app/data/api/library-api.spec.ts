import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { LibraryApi } from './library-api';

describe('LibraryApi', () => {
  let api: LibraryApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(LibraryApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads a page of saved albums with its paging info', async () => {
    const result = firstValueFrom(api.savedAlbums({ page: 2, pageSize: 50 }));
    const req = http.expectOne((r) => r.url === '/api/v1/me/albums');
    expect(req.request.params.toString()).toBe('page=2&pageSize=50');
    req.flush([], { headers: { 'X-Pagination': JSON.stringify({ page: 2, pageSize: 50, totalCount: 50, hasNextPage: false }) } });
    expect(await result).toMatchObject({ items: [], page: 2, totalCount: 50, hasNextPage: false });
  });

  it('only sends the paging that was asked for', () => {
    api.followedArtists().subscribe();
    const req = http.expectOne((r) => r.url === '/api/v1/me/following/artists');
    expect(req.request.params.keys()).toEqual([]);
    req.flush([]);
  });

  it('saves and removes albums and playlists, follows and unfollows artists', () => {
    api.saveAlbum('a1').subscribe();
    api.removeAlbum('a1').subscribe();
    api.savePlaylist('p1').subscribe();
    api.removePlaylist('p1').subscribe();
    api.followArtist('desh').subscribe();
    api.unfollowArtist('desh').subscribe();
    for (const url of ['/api/v1/me/albums/a1', '/api/v1/me/playlists/saved/p1', '/api/v1/me/following/artists/desh']) {
      expect(http.match(url).map((req) => req.request.method)).toEqual(['PUT', 'DELETE']);
    }
  });
});
