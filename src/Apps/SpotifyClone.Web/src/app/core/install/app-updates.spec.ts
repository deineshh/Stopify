import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { NavigationStart, Router } from '@angular/router';
import { SwUpdate } from '@angular/service-worker';
import { Subject } from 'rxjs';
import { AppUpdates } from './app-updates';
import { fakeAudioEngine } from '../../testing/audio-engine.fake';

describe('AppUpdates', () => {
  function setup(isEnabled = true) {
    const versionUpdates = new Subject<{ type: string }>();
    const unrecoverable = new Subject<void>();
    const events = new Subject<unknown>();
    const checkForUpdate = vi.fn().mockResolvedValue(false);
    const location = { assign: vi.fn(), reload: vi.fn() };
    const audio = fakeAudioEngine();
    TestBed.configureTestingModule({
      providers: [
        audio.provider,
        { provide: SwUpdate, useValue: { isEnabled, versionUpdates, unrecoverable, checkForUpdate } },
        { provide: Router, useValue: { events } },
        // The test DOM's location can't be spied on.
        { provide: DOCUMENT, useValue: new Proxy(document, { get: (target, key) => (key === 'location' ? location : Reflect.get(target, key)) }) },
      ],
    });
    TestBed.inject(AppUpdates).watch();
    const goTo = (url: string) => events.next(new NavigationStart(1, url));
    return { versionUpdates, unrecoverable, checkForUpdate, location, engine: audio.engine, goTo };
  }

  afterEach(() => vi.useRealTimers());

  it('opens the next page in the new version, unless music plays', () => {
    const { versionUpdates, location, engine, goTo } = setup();
    goTo('/search');
    versionUpdates.next({ type: 'VERSION_DETECTED' });
    goTo('/search');
    versionUpdates.next({ type: 'VERSION_READY' });
    engine.playing.set(true);
    goTo('/album/a1');
    expect(location.assign).not.toHaveBeenCalled();

    engine.playing.set(false);
    goTo('/collection');
    expect(location.assign).toHaveBeenCalledWith('/collection');
  });

  it('looks for one now and then, and reloads when the old one is broken', () => {
    vi.useFakeTimers();
    const { unrecoverable, checkForUpdate, location } = setup();
    vi.advanceTimersByTime(6 * 60 * 60 * 1000);
    expect(checkForUpdate).toHaveBeenCalledTimes(1);
    unrecoverable.next();
    expect(location.reload).toHaveBeenCalled();
  });

  it('does nothing without a service worker', () => {
    const { versionUpdates } = setup(false);
    expect(versionUpdates.observed).toBe(false);
  });
});
