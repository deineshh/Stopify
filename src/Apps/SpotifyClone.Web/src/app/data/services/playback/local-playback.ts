import { Injectable, computed, inject, signal } from '@angular/core';
import { ApiError } from '@core/api/api-error';
import { AudioEngine } from '@core/playback/audio-engine';
import { NO_STREAM, PlaybackStreamDto, RepeatModeDto, StartPlaybackRequestDto } from '../../api/playback.dtos';
import { Track } from '../../models/catalog.models';
import { LocalQueue } from '../../models/local-queue';
import { DownloadStore } from '../downloads/download-store';
import { OfflinePlays } from './offline-plays';

/** The same as the API: a song counts as played after this much listening. */
const COUNTS_AS_PLAYED_SECONDS = 30;

const NEXT_REPEAT_MODE: Record<RepeatModeDto, RepeatModeDto> = { Off: 'All', All: 'Track', Track: 'Off' };

/** What to play, for a session on whichever device. */
export type PlaybackRequest = Omit<StartPlaybackRequestDto, 'deviceId'>;

export interface PlaybackSettings {
  shuffled: boolean;
  repeat: RepeatModeDto;
}

export interface LocalSession extends PlaybackSettings {
  request: PlaybackRequest;
  trackId: string;
}

/** How long the current song has been listened to. */
interface Listening {
  seconds: number;
  /** Where the song was when they were last added up, and when that was. */
  position: number;
  at: number;
  /** It has counted as played, as this one if that was on this device. */
  counted: boolean;
  playId?: string;
}

/**
 * The playback session while there's no connection: what the server does otherwise (the queue,
 * shuffle, repeat, what counts as played), with the songs that are downloaded.
 */
@Injectable({ providedIn: 'root' })
export class LocalPlayback {
  private readonly downloads = inject(DownloadStore);
  private readonly plays = inject(OfflinePlays);
  private readonly engine = inject(AudioEngine);

  private readonly queue = new LocalQueue();
  private listening: Listening = startListening();

  /** Null while the session is on the server. */
  readonly session = signal<LocalSession | null>(null);
  readonly active = computed(() => this.session() !== null);

  /** Null if it isn't downloaded. */
  play(request: PlaybackRequest, settings: PlaybackSettings): PlaybackStreamDto | null {
    const ids = this.idsOf(request).filter((id) => this.isPlayable(id));
    const { startTrackId } = request;
    if (!ids.length || (startTrackId && !ids.includes(startTrackId))) {
      return null;
    }
    this.listen();
    const trackId = this.queue.replace(ids, startTrackId, settings.shuffled);
    return this.start({ ...settings, request, trackId });
  }

  /** Whether `takeOver` would find something to go on with. */
  canTakeOver({ request, trackId }: LocalSession): boolean {
    return this.isPlayable(trackId) || this.idsOf(request).some((id) => this.isPlayable(id));
  }

  /** Goes on with the server's session. `reported`: how far the server knows its song to be. */
  takeOver(session: LocalSession, reported: { seconds: number; at: number }): void {
    const { request, trackId, shuffled } = session;
    const ids = this.idsOf(request).filter((id) => id === trackId || this.isPlayable(id));
    this.queue.replace(ids.includes(trackId) ? ids : [trackId, ...ids], trackId, shuffled);
    this.session.set(session);
    const { seconds, at } = reported;
    this.listening = { seconds, position: seconds, at, counted: seconds >= COUNTS_AS_PLAYED_SECONDS };
  }

  /** The current song, to play it here. */
  stream(startSeconds = 0): PlaybackStreamDto {
    const trackId = this.session()?.trackId;
    const source = trackId ? this.downloads.sourceOf(trackId) : null;
    return trackId && source
      ? { hlsUrl: source, dashUrl: null, startPositionMs: startSeconds * 1000, trackId }
      : NO_STREAM;
  }

  /** The next song, or one further down the queue. */
  next(trackId?: string): PlaybackStreamDto {
    const session = this.session()!;
    if (trackId && !this.queue.skipTo(trackId, session.trackId)) {
      throw new ApiError(400, 'Playback.TrackNotInQueue', "The song isn't in the queue any more.");
    }
    const next =
      trackId ?? this.queue.next(session.trackId, { repeat: session.repeat !== 'Off', shuffled: session.shuffled });
    this.listen();
    return next ? this.start({ ...session, trackId: next }) : NO_STREAM;
  }

  previous(): PlaybackStreamDto {
    const session = this.session()!;
    const previous = this.queue.back(session.trackId);
    this.listen();
    return previous ? this.start({ ...session, trackId: previous }) : NO_STREAM;
  }

  toggleShuffle(): boolean {
    const session = this.session()!;
    const shuffled = !session.shuffled;
    this.queue.setShuffled(shuffled);
    this.session.set({ ...session, shuffled });
    return shuffled;
  }

  toggleRepeat(): RepeatModeDto {
    const session = this.session()!;
    const repeat = NEXT_REPEAT_MODE[session.repeat];
    this.session.set({ ...session, repeat });
    return repeat;
  }

  /** What plays next, in order. */
  upNext(): Track[] {
    return this.queue.upcoming.flatMap((id) => this.downloads.track(id) ?? []);
  }

  /** What the user has queued. */
  get userQueue(): readonly string[] {
    return this.queue.userQueue;
  }

  /** False if none of them is downloaded. */
  enqueue(ids: readonly string[]): boolean {
    const playable = ids.filter((id) => this.isPlayable(id));
    this.queue.enqueue(playable);
    return playable.length > 0;
  }

  removeFromQueue(id: string): void {
    this.queue.remove(id);
  }

  /** The song was moved to this position. From the start it can count again. */
  seekTo(seconds: number): void {
    this.listen();
    this.listening = seconds === 0 ? startListening() : { ...this.listening, position: seconds };
  }

  /** Adds up the listening since the last time. Skipping ahead isn't listening. */
  listen(): void {
    const session = this.session();
    if (!session) {
      return;
    }
    const { listening } = this;
    const now = Date.now();
    const position = this.engine.currentTime();
    listening.seconds += Math.max(0, Math.min(position - listening.position, (now - listening.at) / 1000));
    listening.position = position;
    listening.at = now;
    if (!listening.counted && listening.seconds >= COUNTS_AS_PLAYED_SECONDS) {
      listening.counted = true;
      listening.playId = this.plays.record({ ...session.request, trackId: session.trackId });
    }
  }

  /** The server has the session again. If it's going to count the current song, this device doesn't. */
  async end(): Promise<void> {
    this.listen();
    const { playId, position } = this.listening;
    this.session.set(null);
    this.queue.clear();
    if (playId && this.engine.duration() - position >= COUNTS_AS_PLAYED_SECONDS) {
      await this.plays.forget(playId);
    }
  }

  private start(session: LocalSession): PlaybackStreamDto {
    this.session.set(session);
    this.listening = startListening();
    return this.stream();
  }

  /** In order. Only what's downloaded is known. */
  private idsOf({ contextType, contextExternalId, startTrackId, trackIds }: PlaybackRequest): readonly string[] {
    const collection =
      (contextType === 'album' || contextType === 'playlist') && contextExternalId
        ? this.downloads.find({ kind: contextType, id: contextExternalId })
        : undefined;
    const ids = collection?.view.tracks.map((track) => track.id);
    if (!ids) {
      return trackIds ?? (startTrackId ? [startTrackId] : []);
    }
    // A sorted playlist plays the way it's sorted, like on the server.
    return trackIds ? [...new Set([...trackIds.filter((id) => ids.includes(id)), ...ids])] : ids;
  }

  private isPlayable(trackId: string): boolean {
    return this.downloads.sourceOf(trackId) !== null;
  }
}

function startListening(): Listening {
  return { seconds: 0, position: 0, at: Date.now(), counted: false };
}
