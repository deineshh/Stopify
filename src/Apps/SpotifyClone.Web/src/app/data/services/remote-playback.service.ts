import { Injectable, PLATFORM_ID, computed, effect, inject, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Subject, auditTime, catchError, debounceTime, map, merge, of, switchMap } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { ToastService } from '@core/notifications/toast.service';
import { DEVICE_ID } from '@core/playback/device-id';
import { PlaybackControl, PlaybackSignals } from '@core/playback/playback-signals';
import { PlaybackApi } from '../api/playback-api';
import { DeviceDto, PlaybackSessionDto } from '../api/playback.dtos';
import { PlaybackSession } from './playback/playback-session';

/** Several signals come at once when the playback moves: one look is enough. */
const REFRESH_DELAY_MS = 50;
/** How often the position moves on. The other device only reports it when something changes. */
const TICK_MS = 250;
/** While the volume slider moves, the other device hears about it this often. */
const VOLUME_INTERVAL_MS = 150;
/** After that the slider shows what the other device says again. */
const VOLUME_SETTLE_MS = 1500;

/**
 * What plays on another of the user's devices, and the way to control it. That device stays the
 * one that changes the session: this one tells it what to do, and shows what comes of it.
 */
@Injectable({ providedIn: 'root' })
export class RemotePlayback {
  private readonly api = inject(PlaybackApi);
  private readonly auth = inject(AuthStore);
  private readonly signals = inject(PlaybackSignals);
  private readonly toast = inject(ToastService);
  private readonly deviceId = inject(DEVICE_ID);
  private readonly session = inject(PlaybackSession);

  /** The device it plays on; null while that's this one, or none. */
  readonly device = signal<DeviceDto | null>(null);
  readonly isPlaying = signal(false);

  /** The session has changed over there (or this device has just found out about it). */
  readonly changed = new Subject<PlaybackSessionDto>();
  /** The other device is gone. Its song can go on here from this position (in seconds). */
  readonly ended = new Subject<number>();

  /** Where the song was, and when (by this device's clock). */
  private readonly lastPosition = signal({ seconds: 0, at: 0 });
  private readonly now = signal(0);
  readonly positionSeconds = computed(() => {
    const { seconds, at } = this.lastPosition();
    return this.isPlaying() ? seconds + Math.max(0, this.now() - at) / 1000 : seconds;
  });

  /** The volume set here, until the other device has had time to say what it is there. */
  private readonly wantedVolume = signal<number | null>(null);
  private readonly volumeChanges = new Subject<number>();
  /** 0–100; null if the other device can't change it (iPhones). */
  readonly volume = computed(() => this.wantedVolume() ?? this.device()?.volume ?? null);

  private readonly refreshes = new Subject<void>();

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) {
      return;
    }
    // Also after a phone wakes up: it has missed what happened meanwhile. But first the server gets
    // the session back that went on here without a connection.
    effect(() => {
      if (this.signals.online() && !this.session.isLocal()) {
        untracked(() => this.refresh());
      }
    });
    effect(() => {
      if (!this.auth.isAuthenticated()) {
        untracked(() => this.leave());
      }
    });
    effect((onCleanup) => {
      if (this.device() && this.isPlaying()) {
        const timer = setInterval(() => this.now.set(Date.now()), TICK_MS);
        onCleanup(() => clearInterval(timer));
      }
    });

    merge(this.refreshes, this.signals.playbackChanged, this.signals.devicesChanged)
      .pipe(
        debounceTime(REFRESH_DELAY_MS),
        switchMap(() => (this.auth.isAuthenticated() && !this.session.isLocal() ? this.look() : EMPTY)),
        takeUntilDestroyed(),
      )
      .subscribe(({ device, session }) => this.show(device, session));

    this.volumeChanges
      .pipe(auditTime(VOLUME_INTERVAL_MS), takeUntilDestroyed())
      .subscribe((volume) => this.send({ action: 'volume', value: Math.round(volume) }));
    this.volumeChanges
      .pipe(debounceTime(VOLUME_SETTLE_MS), takeUntilDestroyed())
      .subscribe(() => this.wantedVolume.set(null));
  }

  /** Tells the other device what to do. */
  send(control: PlaybackControl): void {
    this.api.control(this.deviceId, control).subscribe({
      error: (error: unknown) => {
        this.toast.show(
          toApiError(error).has('Playback.DeviceNotConnected')
            ? "That device isn't online any more."
            : "Couldn't reach the other device.",
        );
        this.refresh();
      },
    });
  }

  togglePlay(): void {
    const play = !this.isPlaying();
    this.moveTo(this.positionSeconds());
    this.isPlaying.set(play);
    this.send({ action: play ? 'resume' : 'pause' });
  }

  seek(seconds: number): void {
    this.moveTo(seconds);
    this.send({ action: 'seek', value: Math.round(seconds * 1000) });
  }

  setVolume(percent: number): void {
    this.wantedVolume.set(percent);
    this.volumeChanges.next(percent);
  }

  /** It plays on this device now. */
  leave(): void {
    this.device.set(null);
    this.isPlaying.set(false);
    this.wantedVolume.set(null);
  }

  private refresh(): void {
    this.refreshes.next();
  }

  private look() {
    return this.api.devices().pipe(
      switchMap((devices) => {
        const device = devices.find(({ id, isActive }) => isActive && id !== this.deviceId) ?? null;
        return device ? this.api.session().pipe(map((session) => ({ device, session }))) : of({ device, session: null });
      }),
      catchError(() => EMPTY),
    );
  }

  /**
   * It starts with a song that plays over there. One that's paused by then can go on here just as
   * well; but pausing it from here doesn't end it.
   */
  private show(device: DeviceDto | null, session: PlaybackSessionDto | null): void {
    if (!device || !session?.trackId || (!session.isPlaying && !this.device())) {
      if (this.device()) {
        const position = this.positionSeconds();
        this.leave();
        this.ended.next(position);
      }
      return;
    }
    this.device.set(device);
    this.isPlaying.set(session.isPlaying);
    this.moveTo((session.currentPositionMs + (session.isPlaying ? session.msSinceUpdate : 0)) / 1000);
    this.changed.next(session);
  }

  private moveTo(seconds: number): void {
    const at = Date.now();
    this.lastPosition.set({ seconds, at });
    this.now.set(at);
  }
}
