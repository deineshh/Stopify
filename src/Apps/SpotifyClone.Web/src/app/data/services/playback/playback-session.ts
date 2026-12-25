import { Injectable, computed, inject } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import {
  EMPTY,
  Observable,
  TimeoutError,
  catchError,
  concat,
  defer,
  from,
  identity,
  map,
  of,
  switchMap,
  tap,
  throwError,
  timeout,
  toArray,
} from 'rxjs';
import { ApiError, toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { Connection } from '@core/connection/connection';
import { AudioEngine } from '@core/playback/audio-engine';
import { DEVICE_ID } from '@core/playback/device-id';
import { PlaybackApi } from '../../api/playback-api';
import { PlaybackSessionDto, PlaybackStreamDto, RepeatModeDto } from '../../api/playback.dtos';
import { Track } from '../../models/catalog.models';
import { TrackLookup } from '../track-lookup.service';
import { LocalPlayback, LocalSession, PlaybackRequest } from './local-playback';
import { OfflinePlays } from './offline-plays';

/** With a weak signal, downloaded music doesn't wait longer than this for the server. */
const MAX_WAIT_MS = 5_000;

/** The server's session as this device last heard of it. */
interface KnownSession extends LocalSession {
  reported: { seconds: number; at: number };
}

/**
 * The user's playback session. It lives on the server; when that can't be reached, it goes on
 * here with the downloads (`LocalPlayback`), and the server gets it back as soon as it can.
 */
@Injectable({ providedIn: 'root' })
export class PlaybackSession {
  private readonly api = inject(PlaybackApi);
  private readonly local = inject(LocalPlayback);
  private readonly plays = inject(OfflinePlays);
  private readonly lookup = inject(TrackLookup);
  private readonly engine = inject(AudioEngine);
  private readonly auth = inject(AuthStore);
  private readonly connection = inject(Connection);
  private readonly deviceId = inject(DEVICE_ID);

  /** It's on this device now, without the server. */
  readonly isLocal = this.local.active;

  private known: KnownSession | null = null;

  constructor() {
    const state = computed(() => ({
      userId: this.auth.user()?.id,
      online: this.connection.online(),
      local: this.local.session(),
    }));
    toObservable(state)
      .pipe(
        switchMap(({ userId, online, local }) => {
          if (!userId) {
            this.known = null;
            return local ? from(this.local.end()) : EMPTY;
          }
          if (!online) {
            return EMPTY;
          }
          return (local ? this.handOver(local) : from(this.plays.send())).pipe(
            // The browser's storage failed: there's nothing to do about it.
            catchError(() => EMPTY),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe();
  }

  /** Null when the user has never played anything. */
  get(): Observable<PlaybackSessionDto | null> {
    return this.run(
      () => this.api.session().pipe(tap((session) => this.remember(session))),
      () => this.localSession(),
    );
  }

  play(request: PlaybackRequest): Observable<PlaybackStreamDto> {
    const { shuffled, repeat } = this.local.session() ?? this.known ?? { shuffled: false, repeat: 'Off' as const };
    const playHere = () => this.local.play(request, { shuffled, repeat });
    return defer(() => {
      if (this.isLocal() || !this.connection.online()) {
        const stream = playHere();
        return stream ? of(stream) : throwError(() => new ApiError(0, 'Network.Unavailable', 'Not downloaded.'));
      }
      return this.api.play({ deviceId: this.deviceId, ...request }).pipe(
        this.local.canTakeOver({ request, trackId: request.startTrackId ?? '', shuffled, repeat }) ? this.dontWait() : identity,
        tap(({ trackId }) => {
          this.known = trackId ? { request, trackId, shuffled, repeat, reported: atStart() } : null;
        }),
        catchError((error: unknown) => {
          const stream = toApiError(error).isNetworkError ? playHere() : null;
          return stream ? of(stream) : throwError(() => error);
        }),
      );
    });
  }

  next(trackId?: string): Observable<PlaybackStreamDto> {
    return this.run(
      () => this.api.next(this.deviceId, trackId).pipe(tap((stream) => this.onSong(stream))),
      () => this.local.next(trackId),
    );
  }

  previous(): Observable<PlaybackStreamDto> {
    return this.run(
      () => this.api.previous(this.deviceId).pipe(tap((stream) => this.onSong(stream))),
      () => this.local.previous(),
    );
  }

  /** Goes on with it on another device, or here (then with a stream). */
  transfer(targetDeviceId: string): Observable<PlaybackStreamDto> {
    const request = this.api.transfer(this.deviceId, targetDeviceId);
    return targetDeviceId === this.deviceId
      ? this.run(
          () => request,
          () => this.local.stream(this.known?.reported.seconds),
        )
      : request;
  }

  resume(): Observable<void> {
    return this.isLocal() ? of(undefined) : this.api.resume(this.deviceId);
  }

  pause(): Observable<void> {
    return this.isLocal() ? of(this.local.listen()) : this.api.pause(this.deviceId);
  }

  /** Reports where the song is. */
  sync(positionMs: number): Observable<void> {
    return this.isLocal()
      ? of(this.local.listen())
      : this.api.sync(this.deviceId, positionMs).pipe(tap(() => this.onReported(positionMs)));
  }

  seek(positionMs: number): Observable<void> {
    return this.isLocal()
      ? of(this.local.seekTo(positionMs / 1000))
      : this.api.seek(this.deviceId, positionMs).pipe(tap(() => this.onReported(positionMs)));
  }

  toggleShuffle(): Observable<boolean> {
    return this.run(
      () => this.api.toggleShuffle(this.deviceId).pipe(tap((shuffled) => this.known && (this.known.shuffled = shuffled))),
      () => this.local.toggleShuffle(),
    );
  }

  /** Cycles Off → All → Track and returns the new mode. */
  toggleRepeat(): Observable<RepeatModeDto> {
    return this.run(
      () => this.api.toggleRepeat(this.deviceId).pipe(tap((repeat) => this.known && (this.known.repeat = repeat))),
      () => this.local.toggleRepeat(),
    );
  }

  /** What plays next, in order. */
  upNext(): Observable<Track[]> {
    return this.run(
      () => this.api.queue().pipe(switchMap((queue) => this.lookup.tracks(queue.tracksInQueue))),
      () => this.local.upNext(),
    );
  }

  addToQueue(trackIds: readonly string[]): Observable<void> {
    return this.run(
      () => (trackIds.length === 1 ? this.api.addToQueue(trackIds[0]) : this.api.addManyToQueue(trackIds)),
      () => {
        if (!this.local.enqueue(trackIds)) {
          throw new ApiError(0, 'Network.Unavailable', 'Not downloaded.');
        }
      },
    );
  }

  removeFromQueue(trackId: string): Observable<void> {
    return this.run(
      () => this.api.removeFromQueue(trackId),
      () => this.local.removeFromQueue(trackId),
    );
  }

  /** On the server, or here when it can't be reached and the downloads have something to go on with. */
  private run<T>(onServer: () => Observable<T>, here: () => T): Observable<T> {
    return defer(() => {
      const { known } = this;
      if (this.isLocal()) {
        return of(here());
      }
      if (!known || !this.local.canTakeOver(known)) {
        return onServer();
      }
      const takeOver = () => {
        this.local.takeOver(known, known.reported);
        return of(here());
      };
      if (!this.connection.online()) {
        return takeOver();
      }
      return onServer().pipe(
        this.dontWait(),
        catchError((error: unknown) => (toApiError(error).isNetworkError ? takeOver() : throwError(() => error))),
      );
    });
  }

  private dontWait<T>() {
    return (request: Observable<T>) =>
      request.pipe(
        timeout({ first: MAX_WAIT_MS }),
        catchError((error: unknown) => {
          if (!(error instanceof TimeoutError)) {
            return throwError(() => error);
          }
          this.connection.lost();
          return throwError(() => new ApiError(0, 'Network.Unavailable', 'It took too long.'));
        }),
      );
  }

  /**
   * Gives the session back to the server, at the song and position it's at here. A new one is
   * tried whenever something changes here in the meantime. If nothing plays here but something does
   * on another of the user's devices, that one keeps it.
   */
  private handOver(local: LocalSession): Observable<unknown> {
    const { deviceId } = this;
    const { request, trackId, shuffled, repeat } = local;
    return this.api.session().pipe(
      switchMap((session) => {
        if (session?.isPlaying && session.deviceId !== deviceId && !this.engine.playing()) {
          return of(null);
        }
        const wasShuffled = session?.isShuffled ?? false;
        return concat(
          // Before it plays: turned off later, the songs before this one would play again.
          wasShuffled && !shuffled
            ? this.api.resume(deviceId).pipe(switchMap(() => this.api.toggleShuffle(deviceId)))
            : EMPTY,
          this.api.play({ deviceId, ...request, startTrackId: trackId }),
          defer(() => this.api.seek(deviceId, this.engine.currentTime() * 1000)),
          !wasShuffled && shuffled ? this.api.toggleShuffle(deviceId) : EMPTY,
          ...repeatSteps(session?.repeatMode ?? 'Off', repeat).map(() => this.api.toggleRepeat(deviceId)),
          this.local.userQueue.length ? this.api.addManyToQueue(this.local.userQueue) : EMPTY,
          defer(() => (this.engine.playing() ? EMPTY : this.api.pause(deviceId))),
        ).pipe(
          toArray(),
          tap(() => {
            this.known = { ...local, reported: { seconds: this.engine.currentTime(), at: Date.now() } };
          }),
        );
      }),
      catchError((error: unknown) =>
        // Without a connection it's tried again as soon as there is one. Anything else (the album is
        // gone, say) won't get better: the song just goes on.
        toApiError(error).isNetworkError ? EMPTY : of(null),
      ),
      switchMap(() => this.local.end()),
    );
  }

  private localSession(): PlaybackSessionDto {
    const { request, trackId, shuffled, repeat } = this.local.session()!;
    return {
      id: '',
      userId: '',
      trackId,
      deviceId: this.deviceId,
      contextType: request.contextType,
      contextExternalId: request.contextExternalId,
      currentPositionMs: this.engine.currentTime() * 1000,
      msSinceUpdate: 0,
      isPlaying: this.engine.playing(),
      isShuffled: shuffled,
      repeatMode: repeat,
      updatedAtUtc: new Date().toISOString(),
    };
  }

  private remember(session: PlaybackSessionDto | null): void {
    if (!session?.trackId) {
      this.known = null;
      return;
    }
    const { contextType, contextExternalId, trackId, isShuffled, repeatMode, currentPositionMs } = session;
    // What a search found, or how a playlist is sorted, isn't in the session: if it was played here, it's known.
    const played = this.known?.request;
    const trackIds =
      played?.contextType === contextType && played.contextExternalId === contextExternalId ? played.trackIds : undefined;
    this.known = {
      request: {
        contextType,
        contextExternalId,
        startTrackId: trackId,
        trackIds: trackIds ?? (contextType === 'search' ? [trackId] : undefined),
      },
      trackId,
      shuffled: isShuffled,
      repeat: repeatMode,
      reported: { seconds: currentPositionMs / 1000, at: Date.now() },
    };
  }

  private onSong({ trackId }: PlaybackStreamDto): void {
    if (this.known && trackId) {
      this.known = { ...this.known, trackId, reported: atStart() };
    }
  }

  private onReported(positionMs: number): void {
    if (this.known) {
      this.known.reported = { seconds: positionMs / 1000, at: Date.now() };
    }
  }
}

function atStart() {
  return { seconds: 0, at: Date.now() };
}

/** How many times to press Repeat to get from one mode to another. */
function repeatSteps(from: RepeatModeDto, to: RepeatModeDto): unknown[] {
  const modes: readonly RepeatModeDto[] = ['Off', 'All', 'Track'];
  return Array.from({ length: (modes.indexOf(to) - modes.indexOf(from) + modes.length) % modes.length });
}
