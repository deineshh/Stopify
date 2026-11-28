import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PlayerService } from '@data/services/player.service';
import { MediaSessionSync } from './media-session';

describe('MediaSessionSync', () => {
  const original = Object.getOwnPropertyDescriptor(navigator, 'mediaSession');

  class FakeMetadata {
    constructor(readonly init: MediaMetadataInit) {}
  }

  function setup() {
    const handlers = new Map<string, MediaSessionActionHandler>();
    const session = {
      metadata: null as FakeMetadata | null,
      playbackState: 'none',
      setActionHandler: vi.fn((action: string, handler: MediaSessionActionHandler) => handlers.set(action, handler)),
      setPositionState: vi.fn(),
    };
    Object.defineProperty(navigator, 'mediaSession', { value: session, configurable: true });
    vi.stubGlobal('MediaMetadata', FakeMetadata);

    const player = {
      track: signal<object | null>(null),
      isPlaying: signal(false),
      durationSeconds: signal(0),
      positionSeconds: signal(0),
      resume: vi.fn(),
      pause: vi.fn(),
      next: vi.fn(),
      previous: vi.fn(),
      seekBy: vi.fn(),
      seekToSeconds: vi.fn(),
    };
    TestBed.configureTestingModule({ providers: [{ provide: PlayerService, useValue: player }] });
    TestBed.inject(MediaSessionSync).start();
    const flush = () => TestBed.inject(ApplicationRef).whenStable();
    const action = (name: string, details: Partial<MediaSessionActionDetails> = {}) =>
      handlers.get(name)!({ action: name as MediaSessionAction, ...details });
    return { session, player, flush, action };
  }

  afterEach(() => {
    vi.unstubAllGlobals();
    if (original) {
      Object.defineProperty(navigator, 'mediaSession', original);
    } else {
      delete (navigator as { mediaSession?: unknown }).mediaSession;
    }
  });

  it("shows the song's title, artists, album and cover in the OS media controls", async () => {
    const { session, player, flush } = setup();
    await flush();
    expect(session.metadata).toBeNull();
    expect(session.playbackState).toBe('none');

    player.track.set({
      title: 'Song',
      artists: [{ id: 'a', name: 'One' }, { id: 'b', name: 'Two' }],
      album: { id: 'al', name: 'Album' },
      cover: '/covers/x.jpg',
    });
    player.isPlaying.set(true);
    await flush();
    expect(session.metadata!.init).toEqual({
      title: 'Song',
      artist: 'One, Two',
      album: 'Album',
      artwork: [{ src: new URL('/covers/x.jpg', location.href).href }],
    });
    expect(session.playbackState).toBe('playing');

    player.isPlaying.set(false);
    await flush();
    expect(session.playbackState).toBe('paused');
  });

  it('passes the media keys to the player', () => {
    const { player, action } = setup();
    action('play');
    action('pause');
    action('nexttrack');
    action('previoustrack');
    action('seekforward');
    action('seekbackward', { seekOffset: 30 });
    action('seekto', { seekTime: 42 });
    expect(player.resume).toHaveBeenCalledTimes(1);
    expect(player.pause).toHaveBeenCalledTimes(1);
    expect(player.next).toHaveBeenCalledTimes(1);
    expect(player.previous).toHaveBeenCalledTimes(1);
    expect(player.seekBy.mock.calls).toEqual([[10], [-30]]);
    expect(player.seekToSeconds).toHaveBeenCalledWith(42);
  });

  it('keeps the position bar up to date, at most once a second', async () => {
    const { session, player, flush } = setup();
    player.track.set({ title: 'x', artists: [], album: { id: 'a', name: 'a' }, cover: '' });
    player.durationSeconds.set(200);
    player.positionSeconds.set(10.2);
    await flush();
    expect(session.setPositionState).toHaveBeenLastCalledWith({ duration: 200, position: 10, playbackRate: 1 });

    const calls = session.setPositionState.mock.calls.length;
    player.positionSeconds.set(10.7);
    await flush();
    expect(session.setPositionState.mock.calls.length).toBe(calls);

    player.positionSeconds.set(11.1);
    await flush();
    expect(session.setPositionState).toHaveBeenLastCalledWith({ duration: 200, position: 11, playbackRate: 1 });
  });
});
