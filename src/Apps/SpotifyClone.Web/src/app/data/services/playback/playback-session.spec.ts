import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ToastService } from '@core/notifications/toast.service';
import { DEVICE_ID } from '@core/playback/device-id';
import { Track } from '../../models/catalog.models';
import { DownloadStore } from '../downloads/download-store';
import { PlayerService } from '../player.service';
import { PlaybackSession } from './playback-session';
import { fakeAudioEngine } from '../../../testing/audio-engine.fake';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { TEST_USER } from '../../../testing/auth.fixtures';
import { albumDto, streamDto, trackDto } from '../../../testing/catalog.fixtures';
import { fakeConnection } from '../../../testing/connection.fake';
import { fakeDownloads } from '../../../testing/downloads.fakes';
import { provideTestDefaults } from '../../../testing/test-providers';

const API = '/api/v1/me/playback';
const album = { kind: 'album', id: 'a1' } as const;

const song = (id: string): Track => ({
  id,
  title: `Song ${id}`,
  artists: [],
  album: { id: 'a1', name: 'BAKPAKK' },
  cover: '',
  durationSeconds: 180,
});

/** What the player does with and without a connection. The album `a1` is downloaded, but not its song `t4`. */
describe('PlaybackSession', () => {
  async function setup({ online = true } = {}) {
    const downloads = fakeDownloads();
    downloads.storage.owner = { userId: TEST_USER.id, validUntil: Date.now() + 86_400_000 };
    const view = {
      id: 'a1',
      title: 'BAKPAKK',
      typeLabel: 'Album',
      cover: '',
      artists: [],
      releaseDate: null,
      tracks: ['t1', 't2', 't3', 't4'].map(song),
      totalDurationSeconds: 720,
      moreBy: null,
    };
    await downloads.storage.saveCollection({ ...album, addedAt: 1, view });
    for (const id of ['t1', 't2', 't3']) {
      await downloads.storage.saveTrack({ id, source: `/audio/${id}/media_1.m3u8`, files: [], bytes: 1 });
    }
    const audio = fakeAudioEngine();
    const connection = fakeConnection(online);
    TestBed.configureTestingModule({
      providers: [
        ...provideTestDefaults(),
        ...downloads.providers,
        mockAuthStore('authenticated').provider,
        audio.provider,
        connection.provider,
        { provide: DEVICE_ID, useValue: 'd1' },
      ],
    });
    const store = TestBed.inject(DownloadStore);
    await store.open(TEST_USER.id);
    const player = TestBed.inject(PlayerService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    http.match(API).forEach((req) => (online ? req.flush(null) : req.error(new ProgressEvent('error'))));
    await settle();
    const { engine } = audio;
    return {
      player,
      http,
      engine,
      ...connection,
      store,
      plays: downloads.storage.plays,
      session: TestBed.inject(PlaybackSession),
      toast: () => TestBed.inject(ToastService).current()?.text,
      /** The song the engine was last given. */
      loaded: () => engine.load.mock.lastCall?.[0],
      /** Plays the album online, from its first song. */
      playOnline: () => {
        player.play(album);
        http.expectOne(`${API}/play`).flush(streamDto('t1'));
        http.expectOne('/api/v1/tracks/t1').flush(trackDto('t1', 'a1'));
        http.expectOne('/api/v1/albums/a1').flush(albumDto('a1'));
        TestBed.tick();
      },
    };
  }

  async function settle(): Promise<void> {
    TestBed.tick();
    await new Promise<void>((resolve) => queueMicrotask(resolve));
    TestBed.tick();
  }

  afterEach(() => vi.useRealTimers());

  it('plays the downloads without a connection', async () => {
    const { player, http, session, loaded, toast } = await setup({ online: false });
    player.play(album);
    expect(loaded()).toBe('/audio/t1/media_1.m3u8');
    expect(player.track()?.title).toBe('Song t1');
    expect(player.isCurrentTarget(album)).toBe(true);
    expect(session.isLocal()).toBe(true);

    player.next();
    expect(loaded()).toBe('/audio/t2/media_1.m3u8');
    player.previous();
    expect(loaded()).toBe('/audio/t1/media_1.m3u8');

    player.addToQueue(song('t3'));
    expect(toast()).toBe('Added to queue.');
    let next: string[] = [];
    session.upNext().subscribe((tracks) => (next = tracks.map((track) => track.id)));
    // Without the one that isn't here.
    expect(next).toEqual(['t3', 't2', 't3']);
    player.removeFromQueue(song('t3'));
    player.skipTo({ id: 't2' });
    expect(loaded()).toBe('/audio/t2/media_1.m3u8');

    player.play({ ...album, trackId: 't4' });
    expect(toast()).toBe("You're offline. Only your downloads play now.");
    player.play({ kind: 'artist', id: 'desh' });
    expect(loaded()).toBe('/audio/t2/media_1.m3u8');
    http.expectNone((req) => req.url.startsWith(`${API}/`));
  });

  it('repeats and shuffles, and stops at the end', async () => {
    const { player, engine, loaded } = await setup({ online: false });
    player.toggleAutoplay();
    player.play({ ...album, trackId: 't3' });
    player.next();
    expect(engine.pause).toHaveBeenCalled();
    expect(engine.seek).toHaveBeenLastCalledWith(0);

    player.cycleRepeat();
    expect(player.repeat()).toBe('all');
    player.next();
    expect(loaded()).toBe('/audio/t1/media_1.m3u8');
    player.cycleRepeat();
    player.cycleRepeat();
    expect(player.repeat()).toBe('off');
    player.toggleShuffle();
    expect(player.shuffle()).toBe(true);
    player.toggleAutoplay();
  });

  it('goes on here when the connection is lost', async () => {
    const { player, http, online, playOnline, loaded } = await setup();
    playOnline();
    expect(loaded()).toBe('/audio/t1/media_1.m3u8'); // It's downloaded, so it doesn't stream.
    online.set(false);
    player.next();
    http.expectNone(`${API}/next`);
    expect(loaded()).toBe('/audio/t2/media_1.m3u8');
    expect(player.track()?.title).toBe('Song t2');
  });

  it('keeps the order the songs had on the screen', async () => {
    const { player, http, online, loaded } = await setup();
    player.play({ ...album, trackIds: ['t3', 't4', 't1'] });
    const request = http.expectOne(`${API}/play`);
    expect(request.request.body).toMatchObject({ contextExternalId: 'a1', trackIds: ['t3', 't4', 't1'] });
    request.flush(streamDto('t3'));
    http.expectOne('/api/v1/tracks/t3').flush(trackDto('t3', 'a1'));
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1'));
    TestBed.tick();
    expect(loaded()).toBe('/audio/t3/media_1.m3u8');
    online.set(false);
    player.next();
    expect(loaded()).toBe('/audio/t1/media_1.m3u8');
    player.next(); // The ones it didn't mention come last.
    expect(loaded()).toBe('/audio/t2/media_1.m3u8');
  });

  it("doesn't wait long for a weak signal", async () => {
    const { player, http, connection, loaded } = await setup();
    vi.useFakeTimers();
    player.play(album);
    const request = http.expectOne(`${API}/play`);
    vi.advanceTimersByTime(4_900);
    expect(loaded()).toBeUndefined();
    vi.advanceTimersByTime(200);
    expect(request.cancelled).toBe(true);
    expect(connection.lost).toHaveBeenCalled();
    expect(loaded()).toBe('/audio/t1/media_1.m3u8');
  });

  it('gives the session back to the server, as it is here', async () => {
    const { player, http, engine, online, session } = await setup({ online: false });
    player.play(album);
    player.cycleRepeat();
    engine.currentTime.set(42);
    online.set(true);
    await settle();

    http.match(API).forEach((req) => req.flush({ trackId: 't9', deviceId: 'd2', isPlaying: true, isShuffled: true, repeatMode: 'Off', contextType: 'album', contextExternalId: 'a9', currentPositionMs: 0 }));
    // This device takes it over first: only then it may change the shuffle.
    http.expectOne(`${API}/resume`).flush(null);
    http.expectOne(`${API}/shuffle`).flush({ isShuffled: false });
    const play = http.expectOne(`${API}/play`);
    expect(play.request.body).toEqual({ deviceId: 'd1', contextType: 'album', contextExternalId: 'a1', startTrackId: 't1' });
    play.flush(streamDto('t1'));
    const seek = http.expectOne(`${API}/seek`);
    expect(seek.request.body).toEqual({ deviceId: 'd1', positionMs: 42_000 });
    seek.flush(null);
    http.expectOne(`${API}/repeat`).flush({ repeatMode: 'All' });
    http.expectNone(`${API}/pause`);
    expect(session.isLocal()).toBe(false);
    // The song just goes on.
    expect(engine.load).toHaveBeenCalledTimes(1);

    player.next();
    http.expectOne(`${API}/next`).flush(streamDto('t2'));
    expect(engine.load).toHaveBeenLastCalledWith('/audio/t2/media_1.m3u8', 0, true);
  });

  it('leaves the session where music plays, if none plays here', async () => {
    const { player, http, engine, online, session } = await setup({ online: false });
    player.play(album);
    engine.pause();
    online.set(true);
    await settle();
    http.match(API).forEach((req) => req.flush({ trackId: 't9', deviceId: 'd2', isPlaying: true, isShuffled: false, repeatMode: 'Off', contextType: 'album', contextExternalId: 'a9', currentPositionMs: 0 }));
    http.expectNone(`${API}/play`);
    expect(session.isLocal()).toBe(false);
  });

  it('counts a song after 30 seconds of listening, and tells the API later', async () => {
    const { player, http, engine, online, plays, session } = await setup({ online: false });
    vi.useFakeTimers({ toFake: ['Date'] });
    const listen = (seconds: number) => {
      vi.setSystemTime(Date.now() + seconds * 1000);
      engine.currentTime.update((position) => position + seconds);
    };
    player.play(album);
    listen(20);
    session.sync(20_000).subscribe();
    // Skipping ahead isn't listening.
    player.seekToSeconds(170);
    expect(plays.size).toBe(0);
    listen(10);
    session.pause().subscribe();
    expect([...plays.values()]).toEqual([
      { id: expect.any(String), trackId: 't1', contextType: 'album', contextExternalId: 'a1', playedAtUtc: new Date().toISOString() },
    ]);
    player.next();
    listen(29);
    player.next();
    expect(plays.size).toBe(1);

    // The rest of this one is long enough for the server to count it.
    listen(31);
    session.sync(31_000).subscribe();
    expect(plays.size).toBe(2);
    online.set(true);
    await settle();
    http.match(API).forEach((req) => req.flush(null));
    http.expectOne(`${API}/play`).flush(streamDto('t3'));
    http.expectOne(`${API}/seek`).flush(null);
    for (let turn = 0; turn < 5; turn++) {
      await settle();
    }
    const sent = http.expectOne((req) => req.method === 'POST' && req.url === `${API}/history`);
    expect(sent.request.body.plays.map((play: { trackId: string }) => play.trackId)).toEqual(['t1']);
  });

  it("doesn't play them once they have expired", async () => {
    const { player, store, loaded, toast } = await setup({ online: false });
    await store.setValidUntil(Date.now() - 1);
    player.play(album);
    expect(loaded()).toBeUndefined();
    expect(toast()).toBe("You're offline. Only your downloads play now.");
  });
});
