import { DestroyRef, Injectable, PLATFORM_ID, computed, effect, inject, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import {
  EMPTY,
  Observable,
  Subject,
  Subscription,
  catchError,
  debounceTime,
  interval,
  map,
  of,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { waitForConnection } from '@core/connection/api-resource';
import { Connection } from '@core/connection/connection';
import { ToastService } from '@core/notifications/toast.service';
import { AudioEngine } from '@core/playback/audio-engine';
import { DEVICE_ID } from '@core/playback/device-id';
import { PlaybackControl, PlaybackControlTarget, PlaybackSignals } from '@core/playback/playback-signals';
import { PlaybackApi } from '../api/playback-api';
import { DeviceDto, NO_STREAM, PlaybackSessionDto, PlaybackStreamDto } from '../api/playback.dtos';
import { Track } from '../models/catalog.models';
import {
  COLLECTION_KINDS,
  CollectionKind,
  PlaybackContextRef,
  PlaybackTarget,
  RepeatMode,
} from '../models/player.models';
import { CollectionTracks } from './collection-tracks.service';
import { DownloadStore } from './downloads/download-store';
import { PlaybackRequest } from './playback/local-playback';
import { PlaybackSession } from './playback/playback-session';
import { RemotePlayback } from './remote-playback.service';
import { TrackLookup } from './track-lookup.service';

/** How often progress is reported while playing, so another device can pick up where this one was. */
const SYNC_INTERVAL_MS = 10_000;
/** "Previous" restarts the song instead once it has played this long (like Spotify). */
const RESTART_THRESHOLD_SECONDS = 3;
/** The other devices hear about the volume once the slider rests. */
const VOLUME_REPORT_DELAY_MS = 300;
const VOLUME_KEY = 'stopify.volume';
const AUTOPLAY_KEY = 'stopify.autoplay';

/**
 * The player. The playback session (current track, queue, shuffle, repeat, active device) lives
 * on the server, or here without a connection (`PlaybackSession`); this service sends every
 * control there and plays the HLS stream it hands back through `AudioEngine`. Guests are sent to
 * log in when they press play.
 *
 * While another of the user's devices plays, it shows what's playing there and the controls work
 * on that device (`RemotePlayback`).
 */
@Injectable({ providedIn: 'root' })
export class PlayerService {
  private readonly api = inject(PlaybackApi);
  private readonly session = inject(PlaybackSession);
  private readonly collections = inject(CollectionTracks);
  private readonly lookup = inject(TrackLookup);
  private readonly engine = inject(AudioEngine);
  private readonly auth = inject(AuthStore);
  private readonly connection = inject(Connection);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly deviceId = inject(DEVICE_ID);
  private readonly signals = inject(PlaybackSignals);
  private readonly remote = inject(RemotePlayback);
  private readonly downloads = inject(DownloadStore);

  /** The current song; null until something has been played (or a session restored). */
  readonly track = signal<Track | null>(null);
  readonly context = signal<PlaybackContextRef | null>(null, { equal: isSameContext });

  /** The device it plays on and that the controls work on, if it's another one. */
  readonly remoteDevice = this.remote.device.asReadonly();
  readonly isPlaying = computed(() => (this.remoteDevice() ? this.remote.isPlaying() : this.engine.playing()));
  readonly isBuffering = computed(() => !this.remoteDevice() && this.engine.buffering());
  /** Shuffle as the user set it: the session's, or a choice for the next play when there is none yet. */
  readonly shuffle = signal(false);
  /** The session's shuffle on the server; null while there's no session (a new one starts unshuffled). */
  private serverShuffle: boolean | null = null;
  readonly repeat = signal<RepeatMode>('off');
  /** Go on with similar songs when the queue ends. Remembered on this device. */
  readonly autoplay = signal(readStoredAutoplay());
  /** Bumped when a song is queued from here, so the queue panel reloads. */
  readonly queueRevision = signal(0);

  /** 0–100. */
  readonly volume = signal(readStoredVolume());
  private readonly mutedHere = signal(false);
  private readonly volumeHere = computed(() => (this.mutedHere() ? 0 : this.volume()));
  /** The other device's while one plays. */
  readonly effectiveVolume = computed(() => (this.remoteDevice() ? (this.remote.volume() ?? 100) : this.volumeHere()));
  readonly muted = computed(() => (this.remoteDevice() ? this.effectiveVolume() === 0 : this.mutedHere()));
  /** An iPhone that's controlled from here only changes it with its buttons. */
  readonly canSetVolume = computed(() => !this.remoteDevice() || this.remote.volume() !== null);
  /** What the other device goes back to when it's unmuted. */
  private remoteVolumeBefore = 50;

  /** Where a restored session stopped, until its stream is loaded. */
  private readonly restoredPosition = signal(0);
  /** The same as the server knows it: if they differ, the user moved the slider since. */
  private sessionPosition = 0;
  /** Another device or tab plays the session now; this one's song and position are old. */
  private movedAway = false;
  /** This tab has played the session. */
  private started = false;
  /** Slider position (0–100) while the user drags it. */
  private readonly scrubbing = signal<number | null>(null);

  /** The stream's length, rounded: AAC encoding makes it a few ms shorter than the catalog's (2:26.98 → 2:27). */
  readonly durationSeconds = computed(
    () => (this.remoteDevice() ? 0 : Math.round(this.engine.duration())) || this.track()?.durationSeconds || 0,
  );
  readonly positionSeconds = computed(() => {
    const scrub = this.scrubbing();
    if (scrub !== null) {
      return (scrub / 100) * this.durationSeconds();
    }
    if (this.remoteDevice()) {
      return Math.min(this.remote.positionSeconds(), this.durationSeconds() || Infinity);
    }
    return this.engine.hasSource() ? this.engine.currentTime() : this.restoredPosition();
  });
  /** Playback progress, 0–100. */
  readonly progress = computed(() => {
    const duration = this.durationSeconds();
    return duration > 0 ? Math.min(100, (this.positionSeconds() / duration) * 100) : 0;
  });

  private loading?: Subscription;
  private restoring?: Subscription;

  constructor() {
    effect(() => {
      this.engine.setVolume(this.volumeHere() / 100);
      store(VOLUME_KEY, String(this.volume()));
    });
    const volumeReports = new Subject<number>();
    effect(() => {
      if (this.signals.online() && untracked(() => this.engine.canSetVolume())) {
        volumeReports.next(this.volumeHere());
      }
    });
    effect(() => store(AUTOPLAY_KEY, String(this.autoplay())));

    // Restore the session when someone signs in; forget it on sign-out.
    effect(() => {
      const userId = this.auth.user()?.id;
      untracked(() => (userId ? this.restore() : this.reset()));
    });

    effect(() => {
      if (this.engine.playing()) {
        untracked(() => this.signals.announcePlaying());
      }
    });

    const destroyRef = inject(DestroyRef);
    const subscriptions = [
      this.engine.ended.subscribe(() => this.onEnded()),
      this.engine.failed.subscribe(() =>
        this.toast.show(
          this.connection.online() ? "Couldn't play this song." : "You're offline, and this song isn't downloaded.",
        ),
      ),
      this.engine.blocked.subscribe(() => {
        this.reportStopped(this.engine.currentTime());
        this.toast.show('Press play to listen here.');
      }),
      this.signals.stop.subscribe((by) => this.onMovedAway(by)),
      this.signals.start.subscribe(() => this.playHere()),
      this.signals.tabAsked.subscribe(() => {
        if (this.engine.playing()) {
          this.signals.answerTab();
        }
      }),
      this.signals.control.subscribe((control) => this.onControl(control)),
      this.signals.playbackChanged.subscribe(() => this.queueRevision.update((revision) => revision + 1)),
      this.remote.changed.subscribe((session) => this.showRemote(session)),
      this.remote.ended.subscribe((position) => this.onRemoteEnded(position)),
      volumeReports
        .pipe(
          debounceTime(VOLUME_REPORT_DELAY_MS),
          switchMap((volume) => this.api.reportVolume(this.deviceId, volume).pipe(catchError(() => EMPTY))),
        )
        .subscribe(),
    ];
    const browser = isPlatformBrowser(inject(PLATFORM_ID));
    const sync = (browser ? interval(SYNC_INTERVAL_MS) : EMPTY).subscribe(() => {
      if (this.engine.playing()) {
        this.session.sync(this.engine.currentTime() * 1000).subscribe({ error: () => undefined });
      }
    });
    destroyRef.onDestroy(() => [...subscriptions, sync].forEach((subscription) => subscription.unsubscribe()));
  }

  // ---------------------------------------------------------------- what's playing

  /** True while `target` is what's playing (an album card, a playlist header, one track row…). */
  isPlayingTarget(target: PlaybackTarget): boolean {
    return this.isPlaying() && this.isCurrentTarget(target);
  }

  isCurrentTarget(target: PlaybackTarget): boolean {
    const context = this.context();
    // The same song found by another search is still the one that's playing.
    const sameContext =
      target.kind === 'search' ? context?.kind === 'search' : context?.kind === target.kind && context.id === target.id;
    return sameContext && (!target.trackId || this.track()?.id === target.trackId);
  }

  // ---------------------------------------------------------------- controls

  /** Play/pause button of a card, header or row: pauses what's playing, otherwise plays `target`. */
  toggle(target: PlaybackTarget): void {
    if (this.isCurrentTarget(target)) {
      this.togglePlay();
    } else {
      this.play(target);
    }
  }

  /** A tap on a song: plays it, or goes on with it if it's paused. It never pauses. */
  playOrResume(target: PlaybackTarget): void {
    if (this.isCurrentTarget(target)) {
      this.resume();
    } else {
      this.play(target);
    }
  }

  play(target: PlaybackTarget): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { redirect: this.router.url } });
      return;
    }
    if (this.remoteDevice()) {
      this.remote.send({ action: 'play', target: toRequest(target) });
      return;
    }
    this.run(
      this.withStart(target).pipe(
        switchMap((start) => this.start(start)),
        tap(() => {
          this.context.set(toContext(target));
          this.applyShuffleChoice();
        }),
      ),
    );
  }

  togglePlay(): void {
    const track = this.track();
    if (!track) {
      return;
    }
    if (this.remoteDevice()) {
      this.remote.togglePlay();
    } else if (this.isPlaying()) {
      this.engine.pause();
      // Pause doesn't carry a position, so record it first.
      this.session.sync(this.engine.currentTime() * 1000)
        .pipe(switchMap(() => this.session.pause()))
        .subscribe({ error: () => undefined });
    } else if (this.movedAway) {
      this.playHere();
    } else if (this.engine.hasSource()) {
      void this.engine.play();
      this.session.resume().subscribe({ error: () => undefined });
    } else {
      this.resumeRestored(track);
    }
  }

  /** Goes on playing on one of the user's devices, this one or another. */
  moveTo(device: DeviceDto): void {
    if (device.id === this.deviceId) {
      this.playHere();
      return;
    }
    const position = this.engine.playing()
      ? this.session.sync(this.engine.currentTime() * 1000).pipe(catchError(() => of(null)))
      : of(null);
    position.pipe(switchMap(() => this.session.transfer(device.id))).subscribe({
      next: () => {
        this.movedAway = true;
        this.engine.pause();
      },
      error: (error: unknown) => this.toast.show(transferErrorMessage(error)),
    });
  }

  /** Plays songs similar to `track` after it. If it's playing already, it just goes on. */
  startRadio(track: Track): void {
    const radio = { kind: 'radio', id: track.id, trackId: track.id } as const;
    if (this.remoteDevice() || this.track()?.id !== track.id || !this.engine.hasSource()) {
      this.play(radio);
      return;
    }
    this.loading?.unsubscribe();
    this.loading = this.start(radio)
      .pipe(switchMap(() => this.session.seek(this.engine.currentTime() * 1000)))
      .subscribe({
        next: () => {
          this.context.set(toContext(radio));
          this.queueRevision.update((revision) => revision + 1);
          if (!this.isPlaying()) {
            void this.engine.play();
          }
          this.toast.show('Similar songs play next.');
        },
        error: (error: unknown) => this.toast.show(playbackErrorMessage(error)),
      });
  }

  /** Songs like the first one (an artist's most popular song). */
  startRadioOf(collection: { kind: CollectionKind; id: string }): void {
    this.collections.ids(collection).subscribe({
      next: ([id]) => (id ? this.play({ kind: 'radio', id }) : this.toast.show('There is nothing to play here yet.')),
      error: (error: unknown) => this.toast.show(playbackErrorMessage(error)),
    });
  }

  next(): void {
    if (this.remoteDevice()) {
      this.remote.send({ action: 'next' });
    } else if (this.track()) {
      this.run(this.onThisDevice(() => this.session.next()), { whenEmpty: () => this.playSimilar() });
    }
  }

  /** Jumps ahead to a song in the queue; the ones before it are skipped. */
  skipTo({ id }: Pick<Track, 'id'>): void {
    if (this.remoteDevice()) {
      this.remote.send({ action: 'next', trackId: id });
      return;
    }
    this.run(this.onThisDevice(() => this.session.next(id)));
  }

  previous(): void {
    if (!this.track()) {
      return;
    }
    if (this.remoteDevice()) {
      this.remote.send({ action: 'previous' });
      return;
    }
    if (this.positionSeconds() > RESTART_THRESHOLD_SECONDS || !this.engine.hasSource()) {
      this.seekTo(0);
      return;
    }
    this.run(this.onThisDevice(() => this.session.previous()), { whenEmpty: () => this.seekTo(0) });
  }

  /** While dragging the progress slider (0–100): moves the thumb and the time, not the audio. */
  scrub(percent: number): void {
    this.scrubbing.set(percent);
  }

  /** Drag released / key pressed on the progress slider (0–100). */
  seek(percent: number): void {
    this.scrubbing.set(null);
    this.seekTo((percent / 100) * this.durationSeconds());
  }

  /**
   * With a session, shuffles it on the server. Without one (nothing played yet) it's remembered
   * and applied when playback starts, like Spotify's Shuffle button on a playlist page.
   */
  toggleShuffle(): void {
    if (!this.track()) {
      this.shuffle.update((on) => !on);
      return;
    }
    if (this.remoteDevice()) {
      this.remote.send({ action: 'shuffle' });
      return;
    }
    this.onThisDevice(() => this.session.toggleShuffle()).subscribe({
      next: (on) => {
        this.serverShuffle = on;
        this.shuffle.set(on);
      },
      error: () => this.toast.show("Couldn't change shuffle."),
    });
  }

  cycleRepeat(): void {
    if (this.remoteDevice()) {
      this.remote.send({ action: 'repeat' });
    } else if (this.track()) {
      this.onThisDevice(() => this.session.toggleRepeat()).subscribe({
        next: (mode) => this.repeat.set(toRepeatMode(mode)),
        error: () => this.toast.show("Couldn't change repeat."),
      });
    }
  }

  toggleAutoplay(): void {
    this.autoplay.update((on) => !on);
  }

  /** Plays `track` after the current song. */
  addToQueue(track: Track): void {
    this.queue(this.session.addToQueue([track.id]), "Couldn't add this song to the queue.");
  }

  /** Plays all the songs of an album, a playlist or a mix after the current one. */
  addAllToQueue(collection: { kind: CollectionKind; id: string }): void {
    this.queue(
      this.collections.ids(collection).pipe(switchMap((ids) => (ids.length ? this.session.addToQueue(ids) : of(undefined)))),
      "Couldn't add these songs to the queue.",
    );
  }

  /** The queue belongs to a session, so something must be playing. */
  private queue(request: Observable<void>, failure: string): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { redirect: this.router.url } });
      return;
    }
    if (!this.track()) {
      this.toast.show('Play something first, then add songs to its queue.');
      return;
    }
    request.subscribe({
      next: () => {
        this.queueRevision.update((revision) => revision + 1);
        this.toast.show('Added to queue.');
      },
      error: (error: unknown) =>
        this.toast.show(toApiError(error).isNetworkError ? "Couldn't reach Stopify. Check your connection." : failure),
    });
  }

  removeFromQueue(track: Track): void {
    this.session.removeFromQueue(track.id).subscribe({
      next: () => {
        this.queueRevision.update((revision) => revision + 1);
        this.toast.show('Removed from queue.');
      },
      error: () => this.toast.show("Couldn't remove this song from the queue."),
    });
  }

  /** Where the song is right now, in seconds: `positionSeconds` can be a quarter of a second behind. */
  currentPosition(): number {
    return this.remoteDevice() || !this.engine.hasSource() ? this.positionSeconds() : this.engine.position();
  }

  /** Media keys and shortcuts: seek by an offset (seconds, may be negative), within the song. */
  seekBy(deltaSeconds: number): void {
    if (!this.track()) {
      return;
    }
    const duration = this.durationSeconds();
    this.seekTo(Math.max(0, Math.min(duration || Infinity, this.positionSeconds() + deltaSeconds)));
  }

  /** Media keys (the OS "seek to" control): seek to a position in seconds. */
  seekToSeconds(seconds: number): void {
    if (this.track()) {
      this.seekTo(Math.max(0, seconds));
    }
  }

  /** Media keys send play and pause separately; these only act when they change something. */
  resume(): void {
    if (!this.isPlaying()) {
      this.togglePlay();
    }
  }

  pause(): void {
    if (this.isPlaying()) {
      this.togglePlay();
    }
  }

  /** Volume by steps (shortcuts), 0–100. */
  changeVolume(delta: number): void {
    this.setVolume(Math.max(0, Math.min(100, this.effectiveVolume() + delta)));
  }

  toggleMute(): void {
    if (!this.remoteDevice()) {
      this.mutedHere.update((muted) => !muted);
    } else if (this.muted()) {
      this.setVolume(this.remoteVolumeBefore);
    } else {
      this.remoteVolumeBefore = this.effectiveVolume();
      this.setVolume(0);
    }
  }

  setVolume(percent: number): void {
    if (!this.remoteDevice()) {
      this.volume.set(percent);
      this.mutedHere.set(percent === 0);
    } else if (this.canSetVolume()) {
      this.remote.setVolume(percent);
    }
  }

  // ---------------------------------------------------------------- another device

  /** Another device controls this one: does the same as when it's used directly. */
  private onControl({ action, value, trackId, target }: PlaybackControl): void {
    // Another tab has the session.
    if (!this.started || this.movedAway) {
      return;
    }
    switch (action) {
      case 'play':
        this.playFor(target);
        break;
      case 'resume':
        this.resume();
        break;
      case 'pause':
        this.pause();
        break;
      case 'next':
        if (trackId) {
          this.skipTo({ id: trackId });
        } else {
          this.next();
        }
        break;
      case 'previous':
        this.previous();
        break;
      case 'seek':
        this.seekTo((value ?? 0) / 1000);
        break;
      case 'shuffle':
        this.toggleShuffle();
        break;
      case 'repeat':
        this.cycleRepeat();
        break;
      case 'volume':
        this.setVolume(value ?? 0);
        break;
    }
  }

  private playFor(request: PlaybackControlTarget | null | undefined): void {
    const target = request ? toTarget(request) : null;
    const track = this.track();
    if (target?.kind === 'radio' && track && target.trackId === track.id) {
      // The song goes on.
      this.startRadio(track);
    } else if (target) {
      this.play(target);
    }
  }

  private showRemote(session: PlaybackSessionDto): void {
    this.engine.stop();
    this.movedAway = true;
    if (session.trackId) {
      this.applySettings(session, session.trackId);
      this.showTrack(session.trackId);
    }
  }

  /** Like a restored session: pressing play goes on with it here. */
  private onRemoteEnded(position: number): void {
    this.movedAway = false;
    this.started = false;
    this.sessionPosition = position;
    this.restoredPosition.set(position);
  }

  // ---------------------------------------------------------------- internals

  private seekTo(seconds: number): void {
    if (this.remoteDevice()) {
      this.remote.seek(seconds);
      return;
    }
    if (!this.engine.hasSource()) {
      this.restoredPosition.set(seconds);
      return;
    }
    this.engine.seek(seconds);
    this.onThisDevice(() => this.session.seek(seconds * 1000)).subscribe({ error: () => undefined });
  }

  /** Plays the stream a play/next/previous call returns; the latest call wins. */
  private run(request: Observable<PlaybackStreamDto>, options: { whenEmpty?: () => void } = {}): void {
    this.loading?.unsubscribe();
    this.loading = request.subscribe({
      next: (stream) => {
        if (stream.trackId && stream.hlsUrl) {
          this.startStream(stream.trackId, stream.hlsUrl, (stream.startPositionMs ?? 0) / 1000);
        } else {
          (options.whenEmpty ?? (() => this.stopAtStart()))();
        }
      },
      error: (error: unknown) => {
        this.toast.show(
          toApiError(error).isNetworkError && this.downloads.songCount()
            ? "You're offline. Only your downloads play now."
            : playbackErrorMessage(error),
        );
        if (toApiError(error).has('Playback.TrackNotInQueue')) {
          this.queueRevision.update((revision) => revision + 1);
        }
      },
    });
  }

  /** The queue ended: with autoplay on, songs similar to the last one go on. */
  private playSimilar(): void {
    const track = this.track();
    if (!track || !this.autoplay()) {
      this.stopAtStart();
      return;
    }
    const radio = { kind: 'radio', id: track.id } as const;
    this.run(
      this.start(radio).pipe(
        tap(() => this.context.set(radio)),
        // Nothing else to play.
        catchError(() => of(NO_STREAM)),
      ),
    );
  }

  /** The end of the queue: back at the start of the last song (the API marks the session paused). */
  private stopAtStart(): void {
    this.engine.pause();
    this.engine.seek(0);
  }

  /**
   * A song finished by itself. Repeat one plays it again here (Next on the server always moves
   * on, like the Next button); otherwise the server picks what's next.
   */
  private onEnded(): void {
    if (this.repeat() !== 'one') {
      this.next();
      return;
    }
    this.engine.seek(0);
    void this.engine.play();
    this.onThisDevice(() => this.session.seek(0)).subscribe({ error: () => undefined });
  }

  /**
   * Another device or tab plays now: stop here. Pressing play takes the session back, from
   * where it is by then.
   */
  private onMovedAway(by: 'device' | 'tab'): void {
    this.movedAway = !!this.track();
    if (!this.engine.playing()) {
      return;
    }
    this.engine.pause();
    if (by === 'tab') {
      this.toast.show('Playing in another tab.');
      return;
    }
    this.api.devices().subscribe({
      next: (devices) =>
        this.toast.show(`Playing on ${devices.find((device) => device.isActive)?.name ?? 'another device'}.`),
      error: () => this.toast.show('Playing on another device.'),
    });
  }

  /**
   * Plays the user's session here, whichever device had it: the song it's at now, from the same
   * position (or `position`, in seconds) and with the same queue.
   */
  private playHere({ position, orElse }: { position?: number; orElse?: () => Observable<PlaybackStreamDto> } = {}): void {
    this.run(
      this.session.transfer(this.deviceId).pipe(
        switchMap((stream) =>
          this.session.get().pipe(
            catchError(() => of(null)),
            map((session) => {
              if (session?.trackId) {
                this.applySettings(session, session.trackId);
              }
              this.queueRevision.update((revision) => revision + 1);
              return stream;
            }),
          ),
        ),
        switchMap((stream) => (position === undefined ? of(stream) : this.startingAt(position, stream))),
        catchError((error: unknown) =>
          orElse && toApiError(error).status === 404 ? orElse() : throwError(() => error),
        ),
      ),
    );
  }

  private startStream(trackId: string, url: string, startSeconds: number, autoplay = true): void {
    this.remote.leave();
    this.movedAway = false;
    this.started = true;
    this.restoredPosition.set(0);
    this.showTrack(trackId);
    void this.engine.load(this.downloads.sourceOf(trackId) ?? url, startSeconds, autoplay);
  }

  private showTrack(trackId: string): void {
    if (this.track()?.id === trackId) {
      return;
    }
    const downloaded = this.downloads.track(trackId);
    if (downloaded && !this.connection.online()) {
      this.track.set(downloaded);
      return;
    }
    this.lookup
      .track(trackId)
      .pipe(catchError((error: unknown) => (downloaded ? of(downloaded) : throwError(() => error))))
      .subscribe((track) => this.track.set(track));
  }

  /**
   * A restored session has no stream yet: go on with it. The server forgets sessions after a
   * day; then what it played from starts again, at the same song and position.
   */
  private resumeRestored(track: Track): void {
    const position = this.restoredPosition();
    const context = this.context() ?? (track.album.id ? { kind: 'album' as const, id: track.album.id } : null);
    this.playHere({
      position: position === this.sessionPosition ? undefined : position,
      orElse: () =>
        context
          ? this.start({ ...context, trackId: track.id }).pipe(
              switchMap((stream) => this.startingAt(position, stream)),
              tap(() => this.context.set(context)),
            )
          : of(NO_STREAM),
    });
  }

  /** The stream from a position in seconds, which the server gets to know too. */
  private startingAt(position: number, stream: PlaybackStreamDto): Observable<PlaybackStreamDto> {
    const startPositionMs = position * 1000;
    return this.session.seek(startPositionMs).pipe(map(() => ({ ...stream, startPositionMs })));
  }

  /**
   * Skip, seek, shuffle and repeat only work from the active device. If another device took over,
   * resume here first (that moves the session) and try once more.
   */
  private onThisDevice<T>(call: () => Observable<T>): Observable<T> {
    return call().pipe(
      catchError((error: unknown) => {
        const apiError = toApiError(error);
        return apiError.has('Playback.InvalidDevice')
          ? this.session.resume().pipe(switchMap(() => call()))
          : throwError(() => apiError);
      }),
    );
  }

  private start(target: PlaybackTarget): Observable<PlaybackStreamDto> {
    return this.session.play(toRequest(target));
  }

  /**
   * With shuffle on and no song picked, a random one starts, like on Spotify. (A session that is
   * already shuffled does that on the server too, but a new session starts unshuffled and is
   * switched to shuffle after the first song has been picked.)
   */
  private withStart(target: PlaybackTarget): Observable<PlaybackTarget> {
    if (target.kind === 'search' || target.trackId || !this.shuffle()) {
      return of(target);
    }
    return this.collections.ids(target).pipe(
      map((ids) => ({ ...target, trackId: ids.length ? ids[Math.floor(Math.random() * ids.length)] : undefined })),
    );
  }

  /** A new session starts unshuffled: switch it on if the user chose shuffle before playing. */
  private applyShuffleChoice(): void {
    this.serverShuffle ??= false;
    if (this.shuffle() === this.serverShuffle) {
      return;
    }
    this.session.toggleShuffle().subscribe({
      next: (on) => {
        this.serverShuffle = on;
        this.shuffle.set(on);
      },
      error: () => this.toast.show("Couldn't change shuffle."),
    });
  }

  private restore(): void {
    this.restoring = this.session
      .get()
      .pipe(waitForConnection(this.connection))
      .subscribe({
        // Without a connection the user may have played a download in the meantime.
        next: (session) => (session?.trackId && !this.track() ? this.applySession(session, session.trackId) : undefined),
        error: () => undefined,
      });
  }

  private applySession(session: PlaybackSessionDto, trackId: string): void {
    this.applySettings(session, trackId);
    this.sessionPosition = session.currentPositionMs / 1000;
    this.restoredPosition.set(this.sessionPosition);
    this.lookup.track(trackId).subscribe((track) => this.track.set(track));
    // "Playing" on this device, but this page just loaded and plays nothing: either another tab
    // does, or the tab was closed or reloaded mid-song. Then say so, or the session looks busy to
    // every other device.
    if (session.isPlaying && session.deviceId === this.deviceId) {
      this.signals.anotherTabPlays().subscribe((playing) => {
        if (playing) {
          this.movedAway = true;
        } else if (!this.isPlaying()) {
          this.reportStopped(session.currentPositionMs / 1000);
        }
      });
    }
  }

  /** What it plays from, shuffle and repeat. */
  private applySettings(session: PlaybackSessionDto, trackId: string): void {
    this.restoreContext(session, trackId);
    this.shuffle.set(session.isShuffled);
    this.serverShuffle = session.isShuffled;
    this.repeat.set(toRepeatMode(session.repeatMode));
  }

  private restoreContext({ contextType, contextExternalId }: PlaybackSessionDto, trackId: string): void {
    const kind = contextType.toLowerCase();
    if (isCollectionKind(kind)) {
      this.context.set(contextExternalId ? { kind, id: contextExternalId } : null);
      return;
    }
    const current = this.context();
    if (kind === 'search' && current?.kind === 'search' && current.trackIds.includes(trackId)) {
      return;
    }
    this.context.set(null);
    if (kind === 'search') {
      // The session doesn't say what the search found, but what's left of it is in the queue.
      this.session.upNext().subscribe({
        next: (tracks) =>
          this.context.set({ kind: 'search', trackIds: [trackId, ...tracks.map((track) => track.id)] }),
        error: () => undefined,
      });
    }
  }

  /** Records where playback stopped on this device and marks the session paused. */
  private reportStopped(positionSeconds: number): void {
    this.session.sync(positionSeconds * 1000)
      .pipe(switchMap(() => this.session.pause()))
      .subscribe({ error: () => undefined });
  }

  private reset(): void {
    this.loading?.unsubscribe();
    this.restoring?.unsubscribe();
    this.engine.stop();
    this.track.set(null);
    this.context.set(null);
    this.shuffle.set(false);
    this.serverShuffle = null;
    this.repeat.set('off');
    this.restoredPosition.set(0);
    this.movedAway = false;
    this.started = false;
  }
}

/** What to send to play it; `toTarget` is the way back. */
function toRequest(target: PlaybackTarget): PlaybackRequest {
  return {
    contextType: target.kind,
    startTrackId: target.trackId ?? null,
    ...(target.kind === 'search'
      ? { contextExternalId: null, trackIds: target.trackIds }
      : { contextExternalId: target.id, trackIds: target.trackIds }),
  };
}

function toTarget({ contextType, contextExternalId, startTrackId, trackIds }: PlaybackControlTarget): PlaybackTarget | null {
  if (contextType === 'search') {
    return startTrackId ? { kind: 'search', trackIds: trackIds ?? [startTrackId], trackId: startTrackId } : null;
  }
  return isCollectionKind(contextType) && contextExternalId
    ? { kind: contextType, id: contextExternalId, trackId: startTrackId ?? undefined, trackIds: trackIds ?? undefined }
    : null;
}

function isCollectionKind(kind: string): kind is CollectionKind {
  return (COLLECTION_KINDS as readonly string[]).includes(kind);
}

function toContext(target: PlaybackTarget): PlaybackContextRef {
  return target.kind === 'search'
    ? { kind: 'search', query: target.query, trackIds: target.trackIds }
    : { kind: target.kind, id: target.id };
}

function isSameContext(a: PlaybackContextRef | null, b: PlaybackContextRef | null): boolean {
  if (!a || !b || a.kind === 'search' || b.kind === 'search') {
    return a === b;
  }
  return a.kind === b.kind && a.id === b.id;
}

function toRepeatMode(mode: string): RepeatMode {
  switch (mode.toLowerCase()) {
    case 'all':
    case '1':
      return 'all';
    case 'track':
    case '2':
      return 'one';
    default:
      return 'off';
  }
}

function playbackErrorMessage(error: unknown): string {
  const apiError = toApiError(error);
  if (apiError.isNetworkError) {
    return "Couldn't reach Stopify. Check your connection.";
  }
  if (apiError.status === 404) {
    return "This song isn't available right now.";
  }
  if (apiError.has('Playback.TrackNotInQueue')) {
    return "This song isn't in the queue any more.";
  }
  if (apiError.has('Playback.EmptyQueue') || apiError.has('Validation.TrackIds')) {
    return 'There is nothing to play here yet.';
  }
  return "Couldn't start playback.";
}

function transferErrorMessage(error: unknown): string {
  const apiError = toApiError(error);
  if (apiError.status === 404) {
    return 'Play something first, then choose where to listen.';
  }
  return apiError.has('Playback.DeviceNotConnected') ? "That device isn't online any more." : playbackErrorMessage(error);
}

function readStoredVolume(): number {
  try {
    const value = Number(globalThis.localStorage?.getItem(VOLUME_KEY));
    return Number.isFinite(value) && value > 0 && value <= 100 ? value : 50;
  } catch {
    return 50;
  }
}

/** On, unless it was turned off here. */
function readStoredAutoplay(): boolean {
  try {
    return globalThis.localStorage?.getItem(AUTOPLAY_KEY) !== 'false';
  } catch {
    return true;
  }
}

function store(key: string, value: string): void {
  try {
    globalThis.localStorage?.setItem(key, value);
  } catch {
    // Storage full or blocked: it just isn't remembered.
  }
}
