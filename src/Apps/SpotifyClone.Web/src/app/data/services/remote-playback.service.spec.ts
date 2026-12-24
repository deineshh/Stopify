import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ToastService } from '@core/notifications/toast.service';
import { DEVICE_ID } from '@core/playback/device-id';
import { PlaybackControl } from '@core/playback/playback-signals';
import { PlayerService } from './player.service';
import { fakeAudioEngine } from '../../testing/audio-engine.fake';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { albumDto, streamDto, trackDto } from '../../testing/catalog.fixtures';
import { fakeHub } from '../../testing/hub.fake';
import { provideTestDefaults } from '../../testing/test-providers';

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

/** The player of a phone, while the computer plays (and the other way round). */
describe('RemotePlayback', () => {
  const phone = { id: 'phone', name: 'Safari on iOS', type: 'smartphone', isActive: false, volume: null };
  const computer = { id: 'computer', name: 'Chrome on Windows', type: 'computer', isActive: true, volume: 40 };
  const session = (extra: object = {}) => ({
    id: 's1',
    userId: 'u1',
    trackId: 't1',
    deviceId: 'computer',
    contextType: 'album',
    contextExternalId: 'a1',
    currentPositionMs: 30_000,
    msSinceUpdate: 4_000,
    isPlaying: true,
    isShuffled: true,
    repeatMode: 'All',
    updatedAtUtc: '2026-12-24T10:00:00Z',
    ...extra,
  });

  async function setup(devices: object[] = [phone, computer], current: object | null = session()) {
    const audio = fakeAudioEngine();
    const hub = fakeHub({ online: true });
    TestBed.configureTestingModule({
      providers: [
        ...provideTestDefaults(),
        mockAuthStore('authenticated').provider,
        audio.provider,
        hub.provider,
        { provide: DEVICE_ID, useValue: 'phone' },
      ],
    });
    const player = TestBed.inject(PlayerService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    http.expectOne('/api/v1/me/playback').flush(null);
    await wait(0);
    TestBed.tick();
    /** Answers what the phone asks after a signal. */
    const answer = async (nextDevices: object[], nextSession: object | null) => {
      await wait(60);
      http.expectOne('/api/v1/me/playback/devices').flush(nextDevices);
      http.match('/api/v1/me/playback').forEach((req) => req.flush(nextSession));
      http.match('/api/v1/tracks/t1').forEach((req) => req.flush(trackDto('t1')));
      http.match('/api/v1/tracks/t2').forEach((req) => req.flush(trackDto('t2')));
      http.match('/api/v1/albums/a1').forEach((req) => req.flush(albumDto('a1')));
      TestBed.tick();
    };
    await answer(devices, current);
    const sent = () =>
      http.match('/api/v1/me/playback/control').map((req) => {
        req.flush(null);
        const { deviceId, ...control } = req.request.body as PlaybackControl & { deviceId: string };
        expect(deviceId).toBe('phone');
        return control;
      });
    return { player, http, hub: hub.latest()!, engine: audio.engine, answer, sent };
  }

  it('shows what plays on the other device', async () => {
    const { player } = await setup();
    expect(player.remoteDevice()?.name).toBe('Chrome on Windows');
    expect(player.track()?.id).toBe('t1');
    expect(player.context()).toEqual({ kind: 'album', id: 'a1' });
    expect([player.isPlaying(), player.shuffle(), player.repeat()]).toEqual([true, true, 'all']);
    expect(player.effectiveVolume()).toBe(40);
    // It started 34 seconds in, and goes on.
    expect(player.positionSeconds()).toBeGreaterThanOrEqual(34);
    const before = player.positionSeconds();
    await wait(300);
    expect(player.positionSeconds()).toBeGreaterThan(before);
  });

  it('leaves a paused session alone: it can go on here just as well', async () => {
    const { player } = await setup([phone, computer], session({ isPlaying: false }));
    expect(player.remoteDevice()).toBeNull();
  });

  it('controls the other device instead of playing here', async () => {
    const { player, sent, engine, http } = await setup();
    player.togglePlay();
    expect(player.isPlaying()).toBe(false);
    player.togglePlay();
    player.next();
    player.previous();
    player.skipTo({ id: 't9' });
    player.seek(50);
    player.toggleShuffle();
    player.cycleRepeat();
    player.play({ kind: 'playlist', id: 'p1', trackId: 't3' });
    expect(sent()).toEqual([
      { action: 'pause' },
      { action: 'resume' },
      { action: 'next' },
      { action: 'previous' },
      { action: 'next', trackId: 't9' },
      { action: 'seek', value: 90_000 },
      { action: 'shuffle' },
      { action: 'repeat' },
      { action: 'play', target: { contextType: 'playlist', contextExternalId: 'p1', startTrackId: 't3' } },
    ]);
    expect(player.positionSeconds()).toBeCloseTo(90, 0);
    expect(engine.load).not.toHaveBeenCalled();
    http.expectNone((req) => req.url === '/api/v1/me/playback/play');
  });

  it('changes the volume over there, now and then while the slider moves', async () => {
    const { player, sent, engine } = await setup();
    engine.setVolume.mockClear();
    for (const volume of [50, 60, 70]) {
      player.setVolume(volume);
    }
    expect(player.effectiveVolume()).toBe(70);
    await wait(200);
    expect(sent()).toEqual([{ action: 'volume', value: 70 }]);
    player.toggleMute();
    expect(player.muted()).toBe(true);
    player.toggleMute();
    expect(player.effectiveVolume()).toBe(70);
    expect(engine.setVolume).not.toHaveBeenCalled();
    expect(player.volume()).toBe(50);
  });

  it('follows the other device, and keeps the volume of an iPhone alone', async () => {
    const { player, hub, answer } = await setup();
    hub.emit('ReceivePlaybackChanged');
    hub.emit('ReceiveDevicesChanged');
    await answer([phone, { ...computer, volume: null }], session({ trackId: 't2', isPlaying: false, currentPositionMs: 5_000 }));
    expect(player.track()?.id).toBe('t2');
    expect(player.isPlaying()).toBe(false);
    expect(player.positionSeconds()).toBe(5);
    expect(player.remoteDevice()).not.toBeNull();
    expect(player.canSetVolume()).toBe(false);
  });

  it('goes on here from the same position when the other device is gone', async () => {
    const { player, hub, answer, http, engine } = await setup();
    hub.emit('ReceivePlaybackChanged');
    await answer([phone, computer], session({ isPlaying: false, currentPositionMs: 42_000 }));
    hub.emit('ReceiveDevicesChanged');
    await answer([phone], null);
    expect(player.remoteDevice()).toBeNull();
    expect(player.isPlaying()).toBe(false);
    expect(player.positionSeconds()).toBe(42);

    player.togglePlay();
    const transfer = http.expectOne('/api/v1/me/playback/device');
    expect(transfer.request.body).toEqual({ deviceId: 'phone', targetDeviceId: 'phone' });
    transfer.flush({ ...streamDto('t1'), startPositionMs: 42_000 });
    http.expectOne('/api/v1/me/playback').flush(session({ deviceId: 'phone' }));
    expect(engine.load).toHaveBeenCalledWith('/audio/t1/media_0.m3u8', 42, true);
    expect(player.isPlaying()).toBe(true);
  });

  it('says so when the other device cannot be reached any more', async () => {
    const { player, http } = await setup();
    player.next();
    http
      .expectOne('/api/v1/me/playback/control')
      .flush({ title: 'Playback.DeviceNotConnected' }, { status: 400, statusText: 'Bad Request' });
    expect(TestBed.inject(ToastService).current()?.text).toBe("That device isn't online any more.");
  });

  describe('on the device that plays', () => {
    async function playing() {
      const page = await setup([{ ...phone, isActive: true }], null);
      page.player.play({ kind: 'album', id: 'a1' });
      page.http.expectOne('/api/v1/me/playback/play').flush(streamDto('t1'));
      page.http.expectOne('/api/v1/tracks/t1').flush(trackDto('t1'));
      page.http.expectOne('/api/v1/albums/a1').flush(albumDto('a1'));
      const control = (message: PlaybackControl) => page.hub.emit('ReceivePlaybackControl', message);
      return { ...page, control };
    }

    it('does what the other one says', async () => {
      const { player, http, engine, control } = await playing();
      control({ action: 'pause', value: null, trackId: null, target: null });
      expect(engine.pause).toHaveBeenCalled();
      http.expectOne('/api/v1/me/playback/sync').flush(null);
      http.expectOne('/api/v1/me/playback/pause').flush(null);

      control({ action: 'resume' });
      expect(player.isPlaying()).toBe(true);
      http.expectOne('/api/v1/me/playback/resume').flush(null);

      control({ action: 'seek', value: 65_000 });
      expect(engine.seek).toHaveBeenCalledWith(65);
      http.expectOne('/api/v1/me/playback/seek').flush(null);

      control({ action: 'volume', value: 20 });
      expect(player.volume()).toBe(20);

      control({ action: 'next', trackId: 't5' });
      expect(http.expectOne('/api/v1/me/playback/next').request.body).toEqual({ deviceId: 'phone', trackId: 't5' });

      control({
        action: 'play',
        target: { contextType: 'search', contextExternalId: null, startTrackId: 't8', trackIds: ['t8', 't9'] },
      });
      expect(http.expectOne('/api/v1/me/playback/play').request.body).toEqual({
        deviceId: 'phone',
        contextType: 'search',
        contextExternalId: null,
        startTrackId: 't8',
        trackIds: ['t8', 't9'],
      });
    });

    it('says how loud it is once the slider rests', async () => {
      const { player, http } = await playing();
      player.setVolume(30);
      player.setVolume(35.4);
      await wait(350);
      expect(http.expectOne('/api/v1/me/playback/volume').request.body).toEqual({ deviceId: 'phone', volume: 35 });
    });
  });

  it('leaves it to the tab that has the song', async () => {
    const { hub, engine, http } = await setup([{ ...phone, isActive: true }], null);
    hub.emit('ReceivePlaybackControl', { action: 'next' });
    expect(engine.pause).not.toHaveBeenCalled();
    http.expectNone('/api/v1/me/playback/next');
  });
});
