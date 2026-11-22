import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { IngestionApi } from './ingestion-api';

describe('IngestionApi', () => {
  let api: IngestionApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(IngestionApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts a preview and returns its id', async () => {
    const id = firstValueFrom(api.startPreview(['https://youtu.be/a']));
    const request = http.expectOne('/api/v1/imports/previews');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ urls: ['https://youtu.be/a'] });
    request.flush({ previewId: 'p1' });
    expect(await id).toBe('p1');
  });

  it('searches artists and albums for the pickers', () => {
    api.searchArtists('aqua').subscribe();
    api.searchAlbums('aquarium').subscribe();
    const artists = http.expectOne((req) => req.url === '/api/v1/imports/lookup/artists');
    expect(artists.request.params.get('query')).toBe('aqua');
    artists.flush([]);
    const albums = http.expectOne((req) => req.url === '/api/v1/imports/lookup/albums');
    expect(albums.request.params.get('query')).toBe('aquarium');
    albums.flush([]);
  });

  it('creates a batch and returns its id', async () => {
    const id = firstValueFrom(api.create({ artists: [], albums: [], items: [] }));
    http.expectOne((req) => req.method === 'POST' && req.url === '/api/v1/imports').flush({ batchId: 'b1' });
    expect(await id).toBe('b1');
  });

  it('lists batches with paging read from the header', async () => {
    const page = firstValueFrom(api.batches({ pageSize: 20 }));
    const request = http.expectOne((req) => req.url === '/api/v1/imports');
    expect(request.request.params.get('pageSize')).toBe('20');
    expect(request.request.params.has('page')).toBe(false);
    request.flush([{ id: 'b1' }], {
      headers: { 'X-Pagination': JSON.stringify({ page: 1, pageSize: 20, hasNextPage: false, hasPreviousPage: false, totalCount: 1 }) },
    });
    expect((await page).totalCount).toBe(1);
  });

  it('hits the batch action endpoints with escaped ids', () => {
    api.retryItem('b/1', 'i1').subscribe();
    api.publishAnyway('b1').subscribe();
    api.cancel('b1').subscribe();
    http.expectOne('/api/v1/imports/b%2F1/items/i1/retry').flush(null);
    http.expectOne('/api/v1/imports/b1/publish').flush(null);
    http.expectOne('/api/v1/imports/b1/cancel').flush(null);
  });
});
