import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { TrackLookup } from './track-lookup.service';
import { TrackSummaryDto } from '../api/catalog.dtos';
import { albumDto, trackDto } from '../../testing/catalog.fixtures';

describe('TrackLookup', () => {
  let lookup: TrackLookup;
  let http: HttpTestingController;

  const track = (id: string, albumId: string) => trackDto(id, albumId) as unknown as TrackSummaryDto;
  const isAlbumsRequest = (req: { url: string }) => req.url === '/api/v1/albums';

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    lookup = TestBed.inject(TrackLookup);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('looks up several albums together and remembers them', async () => {
    const first = firstValueFrom(lookup.tracks([track('t1', 'a1'), track('t2', 'a2'), track('t3', 'a1')]));
    const request = http.expectOne(isAlbumsRequest);
    expect(request.request.params.getAll('ids')).toEqual(['a1', 'a2']);
    request.flush([albumDto('a2'), albumDto('a1')]);
    expect((await first).map((t) => t.album.name)).toEqual(['Album a1', 'Album a2', 'Album a1']);

    const second = firstValueFrom(lookup.tracks([track('t4', 'a2'), track('t5', 'a3')]));
    // Only the new one; on its own it has the album endpoint.
    http.expectOne('/api/v1/albums/a3').flush(albumDto('a3'));
    expect((await second).map((t) => t.album.name)).toEqual(['Album a2', 'Album a3']);
  });

  it('shows songs whose album is missing, and asks for it again the next time', async () => {
    const tracks = [track('t1', 'a1'), track('t2', 'hidden')];
    const first = firstValueFrom(lookup.tracks(tracks));
    http.expectOne(isAlbumsRequest).flush([albumDto('a1')]);
    expect((await first).map((t) => t.album)).toEqual([
      { id: 'a1', name: 'Album a1' },
      { id: 'hidden', name: '' },
    ]);

    const second = firstValueFrom(lookup.tracks(tracks));
    http.expectOne('/api/v1/albums/hidden').flush(null, { status: 404, statusText: 'Not Found' });
    expect((await second)[1].album.name).toBe('');
  });

  it('still shows the songs when the albums fail to load', async () => {
    const result = firstValueFrom(lookup.tracks([track('t1', 'a1'), track('t2', 'a2')]));
    http.expectOne(isAlbumsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    expect((await result).map((t) => t.title)).toEqual(['Song t1', 'Song t2']);
  });
});
