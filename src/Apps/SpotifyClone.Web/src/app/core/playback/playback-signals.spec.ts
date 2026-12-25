import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { DEVICE_ID } from './device-id';
import { DEVICE_INFO } from './device-info';
import { PlaybackSignals, TABS_CHANNEL } from './playback-signals';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { fakeConnection } from '../../testing/connection.fake';
import { fakeHub } from '../../testing/hub.fake';

describe('PlaybackSignals', () => {
  function setup(status: 'anonymous' | 'authenticated', { reachable = true } = {}) {
    const auth = mockAuthStore(status);
    const { online, provider: connection } = fakeConnection();
    const hub = fakeHub({ online: true, reachable });
    const tabs = Object.assign(new EventTarget(), { postMessage: vi.fn() });
    TestBed.configureTestingModule({
      providers: [
        auth.provider,
        connection,
        hub.provider,
        { provide: DEVICE_ID, useValue: 'device 1' },
        { provide: DEVICE_INFO, useValue: { name: 'Chrome on Windows', type: 'computer' } },
        { provide: TABS_CHANNEL, useValue: tabs },
      ],
    });
    const signals = TestBed.inject(PlaybackSignals);
    TestBed.tick();
    return { signals, hub, auth, tabs, online };
  }

  const flush = () => new Promise((resolve) => setTimeout(resolve));

  it('stays offline while signed out', async () => {
    const { hub } = setup('anonymous');
    await flush();
    expect(hub.connections).toEqual([]);
  });

  it('connects to the streaming hub as this device and relays its signals', async () => {
    const { signals, hub } = setup('authenticated');
    await flush();
    const connection = hub.latest()!;
    expect(connection.url).toBe(
      '/hubs/streaming?deviceId=device%201&deviceName=Chrome%20on%20Windows&deviceType=computer',
    );
    expect(connection.started).toBe(true);

    const stops = vi.fn();
    signals.stop.subscribe(stops);
    connection.emit('ReceiveStopPlayback');
    expect(stops).toHaveBeenCalledExactlyOnceWith('device');

    const others = vi.fn();
    signals.start.subscribe(() => others('start'));
    signals.devicesChanged.subscribe(() => others('devices'));
    connection.emit('ReceiveStartPlayback');
    connection.emit('ReceiveDevicesChanged');
    signals.playbackChanged.subscribe(() => others('playback'));
    signals.control.subscribe(others);
    connection.emit('ReceivePlaybackChanged');
    connection.emit('ReceivePlaybackControl', { action: 'pause' });
    signals.loggedOut.subscribe(() => others('logout'));
    connection.emit('ReceiveLogout');
    expect(others.mock.calls).toEqual([['start'], ['devices'], ['playback'], [{ action: 'pause' }], ['logout']]);
  });

  it('knows whether it is online, also when the connection is lost for a while', async () => {
    const { signals, hub, auth } = setup('authenticated');
    expect(signals.online()).toBe(false);
    await flush();
    expect(signals.online()).toBe(true);

    hub.latest()!.emit('reconnecting');
    expect(signals.online()).toBe(false);
    hub.latest()!.emit('reconnected');
    expect(signals.online()).toBe(true);

    auth.mock.logout();
    TestBed.tick();
    expect(signals.online()).toBe(false);
  });

  it('tells the other tabs when this one plays, and stops when one of them does', () => {
    const { signals, tabs } = setup('anonymous');
    signals.announcePlaying();
    expect(tabs.postMessage).toHaveBeenCalledWith('started');

    const stops = vi.fn();
    signals.stop.subscribe(stops);
    tabs.dispatchEvent(new MessageEvent('message', { data: 'started' }));
    expect(stops).toHaveBeenCalledExactlyOnceWith('tab');
  });

  it('finds out if another tab plays, and lets this one answer', async () => {
    const { signals, tabs } = setup('anonymous');
    const plays = firstValueFrom(signals.anotherTabPlays());
    expect(tabs.postMessage).toHaveBeenCalledWith('who');
    tabs.dispatchEvent(new MessageEvent('message', { data: 'me' }));
    expect(await plays).toBe(true);

    expect(await firstValueFrom(signals.anotherTabPlays())).toBe(false);

    const asked = vi.fn();
    signals.tabAsked.subscribe(asked);
    tabs.dispatchEvent(new MessageEvent('message', { data: 'who' }));
    expect(asked).toHaveBeenCalledTimes(1);
  });

  it("connects as soon as there's a connection, if it couldn't before", async () => {
    const { signals, hub, online } = setup('authenticated', { reachable: false });
    await flush();
    expect(signals.online()).toBe(false);
    expect(hub.connections.length).toBe(1);

    online.set(false);
    TestBed.tick();
    hub.reachable = true;
    online.set(true);
    TestBed.tick();
    await flush();
    expect(hub.connections.length).toBe(2);
    expect(signals.online()).toBe(true);
  });

  it('disconnects on sign-out and reconnects on the next sign-in', async () => {
    const { hub, auth } = setup('authenticated');
    await flush();
    const first = hub.latest()!;

    auth.mock.logout();
    TestBed.tick();
    expect(first.stopped).toBe(true);

    auth.mock.signIn();
    TestBed.tick();
    await flush();
    expect(hub.connections.length).toBe(2);
    expect(hub.latest()!.started).toBe(true);
  });
});
