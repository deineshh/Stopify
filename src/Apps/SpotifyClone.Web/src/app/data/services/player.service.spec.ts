import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { DEVICE_ID } from '@core/playback/device-id';
import { PlaybackSignals } from '@core/playback/playback-signals';
import { ToastService } from '@core/notifications/toast.service';
import { PlayerService } from './player.service';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { fakeAudioEngine } from '../../testing/audio-engine.fake';
import { fakeHub } from '../../testing/hub.fake';

const DEVICE = 'device-1';
const track = (id: string, albumId = 'a1') => ({
  id,
  title: `Song ${id}`,
  duration: '00:03:00',
  releaseDate: null,
  containsExplicitContent: false,
  status: 'published',
  audioFileId: `audio-${id}`,
  albumId,
  mainArtists: [{ id: 'desh', name: 'DESH', status: 'Verified', ownerId: null, avatar: null }],
  featuredArtists: [],
  genres: [],
  moods: [],
});
const album = (id: string) => ({
  id,
  title: `Album ${id}`,
  releaseDate: null,
  status: 'published',
  type: 'album',
  cover: { imageId: `cover-${id}`, width: 1, height: 1, fileType: 'webp', sizeInBytes: 1 },
  mainArtists: [],
  tracks: [],
});
const stream = (trackId: string | null, startPositionMs = 0) => ({
  hlsUrl: trackId ? `/audio/${trackId}/media_0.m3u8` : null,
  dashUrl: null,
  startPositionMs,
  trackId,
});

describe('PlayerService', () => {
  function setup(status: 'anonymous' | 'authenticated' = 'authenticated') {
    const auth = mockAuthStore(status);
    const audio = fakeAudioEngine();
    const hub = fakeHub();
    TestBed.configureTestingModule({
      providers: [...provideTestDefaults(), auth.provider, audio.provider, hub.provider, { provide: DEVICE_ID, useValue: DEVICE }],
    });
    const player = TestBed.inject(PlayerService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    return { player, http, engine: audio.engine, auth, hub };
  }

  const session = (extra: object = {}) => ({
    id: 's1',
    userId: 'u1',
    trackId: 't7',
    deviceId: 'other-device',
    contextType: 'Playlist',
    contextExternalId: 'p1',
    currentPositionMs: 30_000,
    isPlaying: false,
    isShuffled: true,
    repeatMode: 'Track',
    updatedAtUtc: '2026-11-20T00:00:00Z',
    ...extra,
  });

  /** Signed in with no previous session. */
  function signedIn() {
    const ctx = setup();
    ctx.http.expectOne('/api/v1/me/playback').flush(null, { status: 404, statusText: 'Not Found' });
    return ctx;
  }

  const settle = () => TestBed.inject(ApplicationRef).whenStable();

  function expectPost(http: HttpTestingController, path: string): TestRequest {
    const req = http.expectOne((r) => r.method === 'POST' && r.url === `/api/v1/me/playback/${path}`);
    expect(req.request.body.deviceId).toBe(DEVICE);
    return req;
  }

  function expectTransfer(http: HttpTestingController, targetDeviceId: string): TestRequest {
    const req = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/v1/me/playback/device');
    expect(req.request.body).toEqual({ deviceId: DEVICE, targetDeviceId });
    return req;
  }

  /** Answers the track + album lookups that follow a new stream. */
  function flushTrack(http: HttpTestingController, id: string, albumId = 'a1') {
    http.expectOne(`/api/v1/tracks/${id}`).flush(track(id, albumId));
    for (const req of http.match(`/api/v1/albums/${albumId}`)) req.flush(album(albumId));
  }

  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
    TestBed.inject(HttpTestingController).verify();
  });

  it('sends guests to log in instead of playing', () => {
    const { player, http } = setup('anonymous');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    player.play({ kind: 'album', id: 'a1' });
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { redirect: '/' } });
    http.expectNone((r) => r.url.includes('/me/playback'));
  });

  it('starts an album, streams what the server returns and shows its track', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1', trackId: 't2' });

    const req = expectPost(http, 'play');
    expect(req.request.body).toEqual({ deviceId: DEVICE, contextType: 'album', contextExternalId: 'a1', startTrackId: 't2' });
    req.flush(stream('t2'));
    flushTrack(http, 't2');
    await settle();

    expect(engine.load).toHaveBeenCalledWith('/audio/t2/media_0.m3u8', 0, true);
    expect(player.track()).toMatchObject({ id: 't2', title: 'Song t2', cover: '/images/cover-a1/image.webp' });
    expect(player.isPlayingTarget({ kind: 'album', id: 'a1' })).toBe(true);
    expect(player.isPlayingTarget({ kind: 'album', id: 'a1', trackId: 't2' })).toBe(true);
    expect(player.isPlayingTarget({ kind: 'album', id: 'a1', trackId: 't3' })).toBe(false);
    expect(player.isPlayingTarget({ kind: 'playlist', id: 'a1' })).toBe(false);
  });

  it('pauses (recording the position first) and resumes through the API', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'playlist', id: 'p1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    engine.currentTime.set(42.5);

    player.toggle({ kind: 'playlist', id: 'p1' });
    expect(engine.pause).toHaveBeenCalled();
    const sync = http.expectOne('/api/v1/me/playback/sync');
    expect(sync.request.body).toEqual({ deviceId: DEVICE, positionMs: 42500 });
    sync.flush(null);
    expectPost(http, 'pause').flush(null);

    player.togglePlay();
    expect(engine.play).toHaveBeenCalled();
    expectPost(http, 'resume').flush(null);
  });

  it('skips to the next song and stops at the end of the queue', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    player.next();
    expectPost(http, 'next').flush(stream('t2'));
    flushTrack(http, 't2');
    await settle();
    expect(engine.load).toHaveBeenLastCalledWith('/audio/t2/media_0.m3u8', 0, true);
    expect(player.track()?.id).toBe('t2');

    // The song ending asks the server for the next one; nothing left → stop at its start.
    // (The server marks the session paused itself.)
    player.toggleAutoplay();
    engine.ended.next();
    expectPost(http, 'next').flush(stream(null));
    expect(engine.pause).toHaveBeenCalled();
    expect(engine.seek).toHaveBeenLastCalledWith(0);
    expect(player.track()?.id).toBe('t2');
    http.expectNone('/api/v1/me/playback/pause');
  });

  it('goes on with similar songs when the queue ends', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    engine.ended.next();
    expectPost(http, 'next').flush(stream(null));
    const radio = expectPost(http, 'play');
    expect(radio.request.body).toEqual({ deviceId: DEVICE, contextType: 'radio', contextExternalId: 't1', startTrackId: null });
    radio.flush(stream('t8'));
    flushTrack(http, 't8');
    await settle();
    expect(engine.load).toHaveBeenLastCalledWith('/audio/t8/media_0.m3u8', 0, true);
    expect(player.context()).toEqual({ kind: 'radio', id: 't1' });
    expect(engine.pause).not.toHaveBeenCalled();
  });

  it('stops quietly when there is nothing similar to go on with', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    player.next();
    expectPost(http, 'next').flush(stream(null));
    expectPost(http, 'play').flush({ title: 'Validation.TrackIds' }, { status: 400, statusText: 'Bad Request' });
    expect(engine.pause).toHaveBeenCalled();
    expect(engine.seek).toHaveBeenLastCalledWith(0);
    expect(player.context()).toEqual({ kind: 'album', id: 'a1' });
    expect(TestBed.inject(ToastService).current()).toBeFalsy();
  });

  it("starts the radio of the song that's playing without interrupting it", async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    engine.load.mockClear();
    engine.currentTime.set(61);
    const revision = player.queueRevision();

    player.startRadio(player.track()!);
    const radio = expectPost(http, 'play');
    expect(radio.request.body).toMatchObject({ contextType: 'radio', contextExternalId: 't1', startTrackId: 't1' });
    radio.flush(stream('t1'));
    const seek = http.expectOne('/api/v1/me/playback/seek');
    expect(seek.request.body.positionMs).toBe(61_000);
    seek.flush(null);
    expect(engine.load).not.toHaveBeenCalled();
    expect(player.context()).toEqual({ kind: 'radio', id: 't1' });
    expect(player.queueRevision()).toBe(revision + 1);
  });

  it('jumps ahead in the queue, and says when the song is gone from it', async () => {
    const { player, http } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    const queued = { ...player.track()!, id: 't5' };

    player.skipTo(queued);
    const next = expectPost(http, 'next');
    expect(next.request.body.trackId).toBe('t5');
    next.flush({ title: 'Playback.TrackNotInQueue' }, { status: 400, statusText: 'Bad Request' });
    expect(TestBed.inject(ToastService).current()?.text).toBe("This song isn't in the queue any more.");
    expect(player.queueRevision()).toBe(1);

    player.removeFromQueue(queued);
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/v1/me/playback/queue/t5').flush(null);
    expect(player.queueRevision()).toBe(2);
  });

  it('never pauses from a tap on the song that is playing', async () => {
    const { player, http, engine } = signedIn();
    const target = { kind: 'album', id: 'a1', trackId: 't1' } as const;
    player.playOrResume(target);
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    player.playOrResume(target);
    expect(engine.pause).not.toHaveBeenCalled();
    http.expectNone((r) => r.url.endsWith('/play'));
  });

  it('plays the song again when it ends with repeat one, instead of asking for the next', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    player.repeat.set('one');
    engine.currentTime.set(180);

    engine.ended.next();
    http.expectNone((r) => r.url.endsWith('/me/playback/next'));
    expect(engine.seek).toHaveBeenLastCalledWith(0);
    expect(engine.play).toHaveBeenCalled();
    const seek = http.expectOne('/api/v1/me/playback/seek');
    expect(seek.request.body).toEqual({ deviceId: DEVICE, positionMs: 0 });
    seek.flush(null);
  });

  it('marks a session left "playing" on this device as paused after a reload', async () => {
    const { player, http } = setup();
    http.expectOne('/api/v1/me/playback').flush({
      id: 's1',
      userId: 'u1',
      trackId: 't7',
      deviceId: DEVICE,
      contextType: 'Album',
      contextExternalId: 'a1',
      currentPositionMs: 42_000,
      isPlaying: true,
      isShuffled: false,
      repeatMode: 'Off',
      updatedAtUtc: '2026-11-20T00:00:00Z',
    });
    flushTrack(http, 't7');
    const sync = http.expectOne('/api/v1/me/playback/sync');
    expect(sync.request.body).toEqual({ deviceId: DEVICE, positionMs: 42_000 });
    sync.flush(null);
    expectPost(http, 'pause').flush(null);
    await settle();
    expect(player.isPlaying()).toBe(false);
    expect(player.positionSeconds()).toBe(42);
  });

  it("leaves a session playing on another device alone", async () => {
    const { http } = setup();
    http.expectOne('/api/v1/me/playback').flush({
      id: 's1',
      userId: 'u1',
      trackId: 't7',
      deviceId: 'phone',
      contextType: 'Album',
      contextExternalId: 'a1',
      currentPositionMs: 42_000,
      isPlaying: true,
      isShuffled: false,
      repeatMode: 'Off',
      updatedAtUtc: '2026-11-20T00:00:00Z',
    });
    flushTrack(http, 't7');
    await settle();
    http.expectNone('/api/v1/me/playback/pause');
  });

  it('leaves the session alone when another tab is playing it', async () => {
    const { player, http } = setup();
    vi.spyOn(TestBed.inject(PlaybackSignals), 'anotherTabPlays').mockReturnValue(of(true));
    http.expectOne('/api/v1/me/playback').flush(session({ deviceId: DEVICE, isPlaying: true }));
    flushTrack(http, 't7');
    await settle();
    expect(player.isPlaying()).toBe(false);
    http.expectNone((r) => r.url.endsWith('/pause'));
  });

  it('restarts the song on "previous" once it has played a few seconds', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    engine.currentTime.set(10);
    player.previous();
    expect(engine.seek).toHaveBeenCalledWith(0);
    expect(http.expectOne('/api/v1/me/playback/seek').request.body).toEqual({ deviceId: DEVICE, positionMs: 0 });

    engine.currentTime.set(1);
    player.previous();
    expectPost(http, 'previous').flush(stream('t0'));
    flushTrack(http, 't0');
  });

  it('takes the session back when another device is active, then retries', async () => {
    const { player, http } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    player.next();
    expectPost(http, 'next').flush({ title: 'Playback.InvalidDevice' }, { status: 400, statusText: 'Bad Request' });
    expectPost(http, 'resume').flush(null);
    expectPost(http, 'next').flush(stream('t2'));
    flushTrack(http, 't2');
  });

  it('restores the last session on sign-in and continues it where it stopped', async () => {
    const { player, http, engine } = setup();
    http.expectOne('/api/v1/me/playback').flush(session());
    flushTrack(http, 't7');
    await settle();

    expect(player.track()?.id).toBe('t7');
    expect(player.shuffle()).toBe(true);
    expect(player.repeat()).toBe('one');
    expect(player.positionSeconds()).toBe(30);
    expect(engine.load).not.toHaveBeenCalled();

    // The other device has played on since.
    player.togglePlay();
    expectTransfer(http, DEVICE).flush(stream('t8', 12_000));
    http.expectOne('/api/v1/me/playback').flush(session({ trackId: 't8', deviceId: DEVICE, isShuffled: false }));
    flushTrack(http, 't8');
    await settle();
    expect(engine.load).toHaveBeenCalledWith('/audio/t8/media_0.m3u8', 12, true);
    expect(player.track()?.id).toBe('t8');
    expect(player.shuffle()).toBe(false);
  });

  it('continues a restored session where the user moved the slider to', async () => {
    const { player, http, engine } = setup();
    http.expectOne('/api/v1/me/playback').flush(session());
    flushTrack(http, 't7');
    await settle();

    player.seekToSeconds(90);
    player.togglePlay();
    expectTransfer(http, DEVICE).flush(stream('t7', 30_000));
    http.expectOne('/api/v1/me/playback').flush(session({ deviceId: DEVICE }));
    const seek = http.expectOne('/api/v1/me/playback/seek');
    expect(seek.request.body.positionMs).toBe(90_000);
    seek.flush(null);
    await settle();
    expect(engine.load).toHaveBeenCalledWith('/audio/t7/media_0.m3u8', 90, true);
  });

  it('starts what a session played from again when the server has forgotten it', async () => {
    const { player, http, engine } = setup();
    http.expectOne('/api/v1/me/playback').flush(session());
    flushTrack(http, 't7');
    await settle();

    player.togglePlay();
    expectTransfer(http, DEVICE).flush(null, { status: 404, statusText: 'Not Found' });
    const play = expectPost(http, 'play');
    expect(play.request.body).toMatchObject({ contextType: 'playlist', contextExternalId: 'p1', startTrackId: 't7' });
    play.flush(stream('t7'));
    const seek = http.expectOne('/api/v1/me/playback/seek');
    expect(seek.request.body.positionMs).toBe(30_000);
    seek.flush(null);
    await settle();
    expect(engine.load).toHaveBeenCalledWith('/audio/t7/media_0.m3u8', 30, true);
  });

  it('only seeks the audio once the slider is released', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    player.scrub(50);
    expect(player.positionSeconds()).toBe(90);
    expect(engine.seek).not.toHaveBeenCalled();

    player.seek(50);
    expect(engine.seek).toHaveBeenCalledWith(90);
    expect(http.expectOne('/api/v1/me/playback/seek').request.body.positionMs).toBe(90_000);
  });

  it('seeks by an offset within the song (shortcuts and media keys)', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    engine.currentTime.set(3);
    player.seekBy(-5);
    expect(engine.seek).toHaveBeenLastCalledWith(0);
    http.expectOne('/api/v1/me/playback/seek').flush(null);

    engine.currentTime.set(178);
    player.seekBy(5);
    expect(engine.seek).toHaveBeenLastCalledWith(180);
    http.expectOne('/api/v1/me/playback/seek').flush(null);

    player.seekToSeconds(42);
    expect(engine.seek).toHaveBeenLastCalledWith(42);
    http.expectOne('/api/v1/me/playback/seek').flush(null);
  });

  it('only plays on "resume" and only pauses on "pause" (the media keys send them separately)', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    engine.play.mockClear();
    player.resume();
    expect(engine.play).not.toHaveBeenCalled();

    player.pause();
    expect(engine.pause).toHaveBeenCalledTimes(1);
    http.expectOne('/api/v1/me/playback/sync').flush(null);
    expectPost(http, 'pause').flush(null);
    player.pause();
    expect(engine.pause).toHaveBeenCalledTimes(1);
  });

  it('takes shuffle and repeat from the server', async () => {
    const { player, http } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    player.toggleShuffle();
    http.expectOne('/api/v1/me/playback/shuffle').flush({ isShuffled: true });
    expect(player.shuffle()).toBe(true);

    player.cycleRepeat();
    http.expectOne('/api/v1/me/playback/repeat').flush({ repeatMode: 'All' });
    expect(player.repeat()).toBe('all');
  });

  it('plays an artist (their most played songs, which the server knows)', async () => {
    const { player, http } = signedIn();
    player.play({ kind: 'artist', id: 'desh' });
    const play = expectPost(http, 'play');
    expect(play.request.body).toEqual({ deviceId: DEVICE, contextType: 'artist', contextExternalId: 'desh', startTrackId: null });
    play.flush(stream('t9'));
    flushTrack(http, 't9', 'a9');
    await settle();
    expect(player.isPlayingTarget({ kind: 'artist', id: 'desh' })).toBe(true);
    expect(player.isPlayingTarget({ kind: 'album', id: 'a9' })).toBe(false);
  });

  it('starts a random song when shuffle was turned on before playing', async () => {
    vi.spyOn(Math, 'random').mockReturnValue(0.99);
    const { player, http } = signedIn();
    player.toggleShuffle();
    player.play({ kind: 'artist', id: 'desh' });
    const top = http.expectOne((r) => r.url === '/api/v1/artists/desh/top-tracks');
    expect(top.request.params.get('limit')).toBe('100');
    top.flush([track('t1'), track('t2')]);
    const play = expectPost(http, 'play');
    expect(play.request.body).toMatchObject({ contextType: 'artist', contextExternalId: 'desh', startTrackId: 't2' });
    play.flush(stream('t2'));
    http.expectOne('/api/v1/me/playback/shuffle').flush({ isShuffled: true });
    flushTrack(http, 't2');
    await settle();
    expect(player.context()).toEqual({ kind: 'artist', id: 'desh' });

    player.play({ kind: 'genre', id: 'g1' });
    http.expectOne((r) => r.url === '/api/v1/genres/g1/top-tracks').flush([track('t3'), track('t4')]);
    expect(expectPost(http, 'play').request.body).toMatchObject({
      contextType: 'genre',
      contextExternalId: 'g1',
      startTrackId: 't4',
    });
  });

  it('plays a song from search results, then the other results', async () => {
    const { player, http } = signedIn();
    player.play({ kind: 'search', query: 'pan', trackIds: ['t1', 't2', 't3'], trackId: 't2' });
    const play = expectPost(http, 'play');
    expect(play.request.body).toEqual({
      deviceId: DEVICE,
      contextType: 'search',
      contextExternalId: null,
      startTrackId: 't2',
      trackIds: ['t1', 't2', 't3'],
    });
    play.flush(stream('t2'));
    flushTrack(http, 't2');
    await settle();
    expect(player.context()).toEqual({ kind: 'search', query: 'pan', trackIds: ['t1', 't2', 't3'] });
    expect(player.isPlayingTarget({ kind: 'search', query: 'pannonia', trackIds: ['t2'], trackId: 't2' })).toBe(true);
    expect(player.isPlayingTarget({ kind: 'search', query: 'pan', trackIds: ['t1', 't2', 't3'], trackId: 't1' })).toBe(false);
  });

  it('knows a restored search by what is left in its queue', async () => {
    const { player, http } = setup();
    http.expectOne('/api/v1/me/playback').flush(session({ trackId: 't2', contextType: 'search', contextExternalId: null }));
    http.expectOne('/api/v1/me/playback/queue').flush({ currentTrack: track('t2'), tracksInQueue: [track('t1'), track('t3')] });
    flushTrack(http, 't2');
    await settle();
    expect(player.context()).toEqual({ kind: 'search', trackIds: ['t2', 't1', 't3'] });
  });

  it('says so when there are no songs to play', () => {
    const { player, http } = signedIn();
    player.play({ kind: 'artist', id: 'new' });
    expectPost(http, 'play').flush(
      { title: 'Validation.TrackIds', errors: [{ code: 'Validation.TrackIds', description: 'Tracks IDs are required.' }] },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(TestBed.inject(ToastService).current()?.text).toBe('There is nothing to play here yet.');
  });

  it('says so when a song has no audio', () => {
    const { player, http } = signedIn();
    const toast = TestBed.inject(ToastService);
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush({ title: 'Media.NotFound' }, { status: 404, statusText: 'Not Found' });
    expect(toast.current()?.text).toBe("This song isn't available right now.");
  });

  it('stops when another device takes over, and takes it back on play', async () => {
    const { player, http, engine, hub } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    await new Promise((resolve) => setTimeout(resolve));

    hub.latest()!.emit('ReceiveStopPlayback');
    expect(engine.pause).toHaveBeenCalled();
    expect(player.isPlaying()).toBe(false);
    http.expectOne('/api/v1/me/playback/devices').flush([
      { id: DEVICE, name: 'Chrome on Windows', type: 'computer', isActive: false },
      { id: 'phone', name: 'Safari on iOS', type: 'smartphone', isActive: true },
    ]);
    expect(TestBed.inject(ToastService).current()?.text).toBe('Playing on Safari on iOS.');
    http.expectNone((r) => r.url.endsWith('/pause'));

    // By then it's at another song there.
    player.togglePlay();
    expectTransfer(http, DEVICE).flush(stream('t2', 5_000));
    http.expectOne('/api/v1/me/playback').flush(session({ trackId: 't2', deviceId: DEVICE }));
    flushTrack(http, 't2');
    await settle();
    expect(engine.load).toHaveBeenLastCalledWith('/audio/t2/media_0.m3u8', 5, true);
    expect(player.isPlaying()).toBe(true);
  });

  it('moves playback to another device', async () => {
    const { player, http, engine } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();
    engine.currentTime.set(33);

    const phone = { id: 'phone', name: 'Safari on iOS', type: 'smartphone', isActive: false } as const;
    player.moveTo(phone);
    const sync = http.expectOne('/api/v1/me/playback/sync');
    expect(sync.request.body.positionMs).toBe(33_000);
    sync.flush(null);
    expectTransfer(http, 'phone').flush(stream('t1', 33_000));
    expect(player.isPlaying()).toBe(false);
    expect(TestBed.inject(ToastService).current()?.text).toBe('Playing on Safari on iOS.');

    player.moveTo(phone);
    expectTransfer(http, 'phone').flush({ title: 'Playback.DeviceNotConnected' }, { status: 400, statusText: 'Bad Request' });
    expect(TestBed.inject(ToastService).current()?.text).toBe("That device isn't online any more.");
  });

  it('goes on playing when another device moves playback here, or asks for a click if the browser blocks it', async () => {
    const { player, http, engine, hub } = signedIn();
    await new Promise((resolve) => setTimeout(resolve));
    hub.latest()!.emit('ReceiveStartPlayback');
    expectTransfer(http, DEVICE).flush(stream('t7', 20_000));
    http.expectOne('/api/v1/me/playback').flush(session({ deviceId: DEVICE }));
    flushTrack(http, 't7');
    await settle();
    expect(engine.load).toHaveBeenCalledWith('/audio/t7/media_0.m3u8', 20, true);
    expect(player.context()).toEqual({ kind: 'playlist', id: 'p1' });

    engine.blocked.next();
    http.expectOne('/api/v1/me/playback/sync').flush(null);
    expectPost(http, 'pause').flush(null);
    expect(TestBed.inject(ToastService).current()?.text).toBe('Press play to listen here.');
  });

  it('forgets the session on sign-out', async () => {
    const { player, http, engine, auth } = signedIn();
    player.play({ kind: 'album', id: 'a1' });
    expectPost(http, 'play').flush(stream('t1'));
    flushTrack(http, 't1');
    await settle();

    auth.mock.logout();
    TestBed.tick();
    expect(engine.stop).toHaveBeenCalled();
    expect(player.track()).toBeNull();
  });

  it('mutes when the volume is dragged to zero and passes the volume to the audio', () => {
    const { player, engine } = signedIn();
    player.setVolume(0);
    expect(player.muted()).toBe(true);
    expect(player.effectiveVolume()).toBe(0);

    player.setVolume(60);
    TestBed.tick();
    expect(engine.volume).toBe(0.6);
    player.toggleMute();
    TestBed.tick();
    expect(engine.volume).toBe(0);
    expect(player.volume()).toBe(60);
  });

  it('changes the volume by steps, within 0–100, unmuting when raised', () => {
    const { player } = signedIn();
    player.setVolume(95);
    player.changeVolume(10);
    expect(player.volume()).toBe(100);
    player.toggleMute();
    player.changeVolume(10);
    expect(player.muted()).toBe(false);
    expect(player.volume()).toBe(10);
    player.changeVolume(-20);
    expect(player.effectiveVolume()).toBe(0);
  });
});
