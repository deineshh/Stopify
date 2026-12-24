import { TestBed } from '@angular/core/testing';
import { LastPlayed } from './last-played.service';
import { isHistoryRequest } from '../../testing/library.fixtures';
import { playbackTestBed } from '../../testing/playback.harness';
import { albumDto, artistDto } from '../../testing/catalog.fixtures';

describe('LastPlayed', () => {
  async function setup() {
    const bed = playbackTestBed();
    const lastPlayed = TestBed.inject(LastPlayed);
    TestBed.tick();
    const history = bed.http.expectOne(isHistoryRequest);
    expect(history.request.params.get('pageSize')).toBe('50');
    return { ...bed, lastPlayed, history };
  }

  it('knows from the history when something was played last', async () => {
    const { lastPlayed, history, settle } = await setup();
    history.flush([
      { contextType: 'artist', playedAtUtc: '2026-12-24T10:00:00Z', album: null, playlist: null, artist: artistDto('desh') },
      { contextType: 'album', playedAtUtc: '2026-12-23T10:00:00Z', album: albumDto('a1'), playlist: null, artist: null },
    ]);
    await settle();
    expect(lastPlayed.of('desh')).toBe(Date.UTC(2026, 11, 24, 10));
    expect(lastPlayed.of('a1')).toBe(Date.UTC(2026, 11, 23, 10));
    expect(lastPlayed.of('a2')).toBe(0);
  });

  it('adds what is played here', async () => {
    const { lastPlayed, history, settle, startPlaying } = await setup();
    history.flush([]);
    await settle();
    const before = Date.now();
    await startPlaying({ kind: 'playlist', id: 'p1' }, 't1');
    await settle();
    expect(lastPlayed.of('p1')).toBeGreaterThanOrEqual(before);
  });

  it('works without the history', async () => {
    const { lastPlayed, history, settle } = await setup();
    history.flush(null, { status: 500, statusText: 'Server Error' });
    await settle();
    expect(lastPlayed.of('a1')).toBe(0);
  });
});
