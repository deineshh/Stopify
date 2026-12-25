import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { LyricsApi } from './lyrics-api';

describe('LyricsApi', () => {
  let api: LyricsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(LyricsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it("reads a track's lyrics", async () => {
    const result = firstValueFrom(api.lyrics('t1'));
    const lines = [{ text: 'A line', startMs: 1500 }];
    http.expectOne('/api/v1/tracks/t1/lyrics').flush({ trackId: 't1', isSynced: true, provider: null, lines });
    expect(await result).toEqual({ synced: true, provider: null, lines });
  });

  it('reads those of many tracks', async () => {
    const ids = Array.from({ length: 101 }, (_, i) => `t${i}`);
    const result = firstValueFrom(api.lyricsOf(ids));
    const [first, second] = http.match((req) => req.url === '/api/v1/tracks/batch/lyrics');
    expect(first.request.params.getAll('ids')?.length).toBe(100);
    expect(second.request.params.getAll('ids')).toEqual(['t100']);
    first.flush([]);
    second.flush([{ trackId: 't100', isSynced: false, provider: null, lines: [] }]);
    expect([...(await result)]).toEqual([['t100', { synced: false, provider: null, lines: [] }]]);
  });

  it('looks them up', async () => {
    const lines = [{ text: 'A line', startMs: null }];
    const found = firstValueFrom(api.suggestion('t1'));
    http.expectOne('/api/v1/tracks/t1/lyrics/suggestion').flush({ isSynced: false, provider: 'LRCLIB', lines });
    expect(await found).toEqual({ synced: false, provider: 'LRCLIB', lines });

    const nothing = firstValueFrom(api.suggestion('t1'));
    http.expectOne('/api/v1/tracks/t1/lyrics/suggestion').flush(null, { status: 204, statusText: 'No Content' });
    expect(await nothing).toBeNull();
  });

  it('turns 204 into no lyrics', async () => {
    const result = firstValueFrom(api.lyrics('t1'));
    http.expectOne('/api/v1/tracks/t1/lyrics').flush(null, { status: 204, statusText: 'No Content' });
    expect(await result).toBeNull();
  });

  it('saves and removes them', () => {
    const lines = [{ text: 'A line', startMs: null }];
    api.update('t1', lines).subscribe();
    api.delete('t1').subscribe();
    const [put, remove] = http.match('/api/v1/tracks/t1/lyrics');
    expect(put.request.method).toBe('PUT');
    expect(put.request.body).toEqual({ lines });
    expect(remove.request.method).toBe('DELETE');
  });
});
