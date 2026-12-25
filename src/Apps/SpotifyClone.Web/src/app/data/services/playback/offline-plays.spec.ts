import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { OfflinePlays } from './offline-plays';
import { fakeDownloads } from '../../../testing/downloads.fakes';
import { provideTestDefaults } from '../../../testing/test-providers';

describe('OfflinePlays', () => {
  function setup() {
    const { storage, providers } = fakeDownloads();
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), ...providers] });
    const plays = TestBed.inject(OfflinePlays);
    const record = (trackId: string) => plays.record({ trackId, contextType: 'album', contextExternalId: 'a1' });
    return { plays, record, storage, http: TestBed.inject(HttpTestingController) };
  }

  const settle = () => new Promise((resolve) => setTimeout(resolve));

  it('sends them once, with when they were played', async () => {
    const { plays, record, storage, http } = setup();
    const id = record('t1');
    await plays.forget(record('t2'));

    const sent = plays.send();
    await settle();
    const request = http.expectOne('/api/v1/me/playback/history');
    expect(request.request.body).toEqual({
      plays: [{ id, trackId: 't1', contextType: 'album', contextExternalId: 'a1', playedAtUtc: expect.stringMatching(/^20\d\d-.*Z$/) }],
    });
    request.flush(null);
    await sent;
    expect(storage.plays.size).toBe(0);

    await plays.send();
    http.expectNone('/api/v1/me/playback/history');
  });

  it('keeps them when they do not arrive, but not when they are refused', async () => {
    const { plays, record, storage, http } = setup();
    record('t1');
    let sent = plays.send();
    await settle();
    http.expectOne('/api/v1/me/playback/history').error(new ProgressEvent('error'));
    await sent;
    expect(storage.plays.size).toBe(1);

    sent = plays.send();
    await settle();
    http.expectOne('/api/v1/me/playback/history').flush(null, { status: 400, statusText: 'Bad Request' });
    await sent;
    expect(storage.plays.size).toBe(0);
  });

  it('sends as many at once as the API takes', async () => {
    const { plays, record, http } = setup();
    Array.from({ length: 501 }, (_, index) => record(`t${index}`));
    const sent = plays.send();
    for (const size of [500, 1]) {
      await settle();
      const request = http.expectOne('/api/v1/me/playback/history');
      expect(request.request.body.plays.length).toBe(size);
      request.flush(null);
    }
    await sent;
  });
});
