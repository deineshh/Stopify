import { Injectable, Injector, PLATFORM_ID, computed, effect, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PlayerService } from '@data/services/player.service';

const SEEK_OFFSET_SECONDS = 10;

/**
 * Connects the player to the operating system's media controls (Media Session API): the
 * keyboard's media keys, headset buttons, and the lock screen / notification / taskbar player
 * with the song's title, artists and cover.
 */
@Injectable({ providedIn: 'root' })
export class MediaSessionSync {
  private readonly player = inject(PlayerService);
  private readonly injector = inject(Injector);
  private readonly session =
    isPlatformBrowser(inject(PLATFORM_ID)) && typeof navigator !== 'undefined' && 'mediaSession' in navigator
      ? navigator.mediaSession
      : null;
  private started = false;

  start(): void {
    const session = this.session;
    if (!session || this.started) {
      return;
    }
    this.started = true;

    const handlers: [MediaSessionAction, MediaSessionActionHandler][] = [
      ['play', () => this.player.resume()],
      ['pause', () => this.player.pause()],
      ['stop', () => this.player.pause()],
      ['previoustrack', () => this.player.previous()],
      ['nexttrack', () => this.player.next()],
      ['seekbackward', (details) => this.player.seekBy(-(details.seekOffset ?? SEEK_OFFSET_SECONDS))],
      ['seekforward', (details) => this.player.seekBy(details.seekOffset ?? SEEK_OFFSET_SECONDS)],
      ['seekto', (details) => (details.seekTime !== undefined ? this.player.seekToSeconds(details.seekTime) : undefined)],
    ];
    for (const [action, handler] of handlers) {
      try {
        session.setActionHandler(action, handler);
      } catch {
        // This browser doesn't support that action.
      }
    }

    const options = { injector: this.injector };
    effect(() => {
      const track = this.player.track();
      session.metadata = track
        ? new MediaMetadata({
            title: track.title,
            artist: track.artists.map((artist) => artist.name).join(', '),
            album: track.album.name,
            artwork: track.cover ? [{ src: new URL(track.cover, location.href).href }] : [],
          })
        : null;
    }, options);

    effect(() => {
      session.playbackState = this.player.track() ? (this.player.isPlaying() ? 'playing' : 'paused') : 'none';
    }, options);

    // The OS's position bar: once a second is plenty (it moves on by itself while playing) and
    // picks up seeks, song changes and play/pause.
    const second = computed(() => Math.floor(this.player.positionSeconds()));
    effect(() => {
      this.player.isPlaying();
      this.setPosition(this.player.durationSeconds(), second());
    }, options);
  }

  private setPosition(duration: number, position: number): void {
    if (!this.session || typeof this.session.setPositionState !== 'function') {
      return;
    }
    try {
      this.session.setPositionState(
        duration > 0 ? { duration, position: Math.min(position, duration), playbackRate: 1 } : undefined,
      );
    } catch {
      // Out of range for a moment (the stream's length arrives after the position); the next update fixes it.
    }
  }
}
