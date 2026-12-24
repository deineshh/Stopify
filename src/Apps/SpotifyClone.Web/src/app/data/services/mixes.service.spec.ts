import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { MixesService } from './mixes.service';
import { albumDto, artistDto, mixDto, trackDto } from '../../testing/catalog.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('MixesService', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: provideTestDefaults() });
    return { service: TestBed.inject(MixesService), http: TestBed.inject(HttpTestingController) };
  }

  it('gets the mixes, then the albums that come from them', async () => {
    const { service, http } = setup();
    const result = firstValueFrom(service.getMadeForYou());
    http.expectOne('/api/v1/me/mixes').flush([mixDto('m1', 'OnRepeat')]);
    const albums = http.expectOne((req) => req.url === '/api/v1/me/recommendations/albums');
    expect(albums.request.params.get('limit')).toBe('12');
    albums.flush([{ ...albumDto('a1'), releaseDateUtc: null }]);

    const { mixes, albums: cards } = await result;
    expect(mixes).toEqual([
      { id: 'm1', type: 'onRepeat', number: 1, artists: [{ id: 'desh', name: 'DESH' }], cover: '/images/cover-m1/image.webp' },
    ]);
    expect(cards.map((card) => card.title)).toEqual(['Album a1']);
  });

  it('has nothing for someone who has not played enough, or when it fails', async () => {
    const { service, http } = setup();
    const nothing = firstValueFrom(service.getMadeForYou());
    http.expectOne('/api/v1/me/mixes').flush([]);
    expect(await nothing).toEqual({ mixes: [], albums: [] });
    http.expectNone((req) => req.url === '/api/v1/me/recommendations/albums');

    const failed = firstValueFrom(service.getMadeForYou());
    http.expectOne('/api/v1/me/mixes').flush(null, { status: 500, statusText: 'Error' });
    expect(await failed).toEqual({ mixes: [], albums: [] });
  });

  it('gets the songs of a mix with their albums', async () => {
    const { service, http } = setup();
    const result = firstValueFrom(service.getMix('m1'));
    http.expectOne('/api/v1/me/mixes/m1').flush({
      id: 'm1',
      type: 'Daily',
      number: 2,
      tracks: [trackDto('t1'), trackDto('t2', 'a1', { mainArtists: [artistDto('kord', 'Kordhell')] }), trackDto('t3')],
    });
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1'));

    const mix = await result;
    expect(mix).toMatchObject({ type: 'daily', number: 2, cover: '/images/cover-a1/image.webp', totalDurationSeconds: 540 });
    expect(mix.artists.map((artist) => artist.name)).toEqual(['DESH', 'Kordhell']);
    expect(mix.tracks.map((track) => track.id)).toEqual(['t1', 't2', 't3']);
  });
});
