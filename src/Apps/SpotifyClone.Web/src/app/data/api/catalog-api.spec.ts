import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { CatalogApi } from './catalog-api';

describe('CatalogApi', () => {
  let api: CatalogApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(CatalogApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends filters and paging as query parameters, arrays as repeated keys', async () => {
    const page = firstValueFrom(api.albums({ mainArtistIds: ['a1', 'a2'], title: '' }, { page: 2, pageSize: 20 }));
    const request = http.expectOne((req) => req.url === '/api/v1/albums');
    expect(request.request.params.getAll('mainArtistIds')).toEqual(['a1', 'a2']);
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('20');
    expect(request.request.params.has('title')).toBe(false);
    request.flush([{ id: 'x' }], {
      headers: { 'X-Pagination': JSON.stringify({ page: 2, pageSize: 20, hasNextPage: false, hasPreviousPage: true, totalCount: 21 }) },
    });
    const result = await page;
    expect(result.items.length).toBe(1);
    expect(result.totalCount).toBe(21);
  });

  it('looks up any number of tracks and albums, as many at a time as the API takes', async () => {
    const ids = Array.from({ length: 101 }, (_, i) => `t${i}`);
    const tracks = firstValueFrom(api.tracksByIds(ids));
    const [first, second] = http.match((req) => req.url === '/api/v1/tracks/batch');
    expect(first.request.params.getAll('ids')?.length).toBe(100);
    expect(second.request.params.getAll('ids')).toEqual(['t100']);
    second.flush([{ id: 't100' }]);
    first.flush([{ id: 't0' }, { id: 't1' }]);
    // In the order asked for, whichever answer came first.
    expect((await tracks).map((track) => track.id)).toEqual(['t0', 't1', 't100']);

    const albums = firstValueFrom(api.albumsByIds(['a1', 'a2']));
    const request = http.expectOne((req) => req.url === '/api/v1/albums');
    expect(request.request.params.toString()).toBe('ids=a1&ids=a2&pageSize=50');
    request.flush([{ id: 'a2' }]);
    expect((await albums).map((album) => album.id)).toEqual(['a2']);

    expect(await firstValueFrom(api.tracksByIds([]))).toEqual([]);
  });

  it('asks for popular artists and an artist’s top songs', async () => {
    const popular = firstValueFrom(api.popularArtists(12));
    const popularRequest = http.expectOne((req) => req.url === '/api/v1/artists/popular');
    expect(popularRequest.request.params.get('limit')).toBe('12');
    popularRequest.flush([{ id: 'desh' }]);
    expect((await popular).map((artist) => artist.id)).toEqual(['desh']);

    const top = firstValueFrom(api.artistTopTracks('desh', 10));
    const topRequest = http.expectOne((req) => req.url === '/api/v1/artists/desh/top-tracks');
    expect(topRequest.request.params.get('limit')).toBe('10');
    topRequest.flush([{ id: 't1' }]);
    expect((await top).map((track) => track.id)).toEqual(['t1']);
  });

  it('asks for a genre, a mood and their top songs', () => {
    api.genre('genre', 'g1').subscribe();
    http.expectOne('/api/v1/genres/g1').flush({});
    api.genre('mood', 'm1').subscribe();
    http.expectOne('/api/v1/moods/m1').flush({});
    api.genreTopTracks('mood', 'm1', 50).subscribe();
    const top = http.expectOne((req) => req.url === '/api/v1/moods/m1/top-tracks');
    expect(top.request.params.get('limit')).toBe('50');
    top.flush([]);
  });

  it('asks for songs like another one', async () => {
    const related = firstValueFrom(api.relatedTracks('t1', 20));
    const request = http.expectOne((req) => req.url === '/api/v1/tracks/t1/related');
    expect(request.request.params.get('limit')).toBe('20');
    request.flush([{ id: 't2' }]);
    expect((await related).map((track) => track.id)).toEqual(['t2']);
  });

  it('hits the detail, me and search endpoints', () => {
    api.playlist('p1').subscribe();
    api.myPlaylists().subscribe();
    api.search('desh', 5).subscribe();
    http.expectOne('/api/v1/playlists/p1').flush({});
    http.expectOne((req) => req.url === '/api/v1/me/playlists').flush([]);
    const search = http.expectOne((req) => req.url === '/api/v1/search');
    expect(search.request.params.get('searchTerm')).toBe('desh');
    expect(search.request.params.get('limit')).toBe('5');
    search.flush({});
  });

  it('escapes ids in paths', () => {
    api.artist('a/b').subscribe();
    http.expectOne('/api/v1/artists/a%2Fb').flush({});
  });
});
