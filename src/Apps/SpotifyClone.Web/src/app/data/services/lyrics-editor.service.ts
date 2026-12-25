import { Injectable, inject } from '@angular/core';
import { MonoTypeOperatorFunction, Observable, catchError, tap } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { canUploadMusic } from '@core/auth/auth.guards';
import { AuthStore } from '@core/auth/auth.store';
import { ToastService } from '@core/notifications/toast.service';
import { LyricsApi } from '../api/lyrics-api';
import { Track } from '../models/catalog.models';
import { LyricsLine, TrackLyrics } from '../models/lyrics.models';
import { DownloadStore } from './downloads/download-store';
import { LyricsService } from './lyrics.service';
import { PlayerService } from './player.service';

/**
 * Changes to a song's lyrics. Refreshes the lyrics on screen when the song is playing. Errors
 * are passed on (as ApiError): the lyrics dialog shows them inline.
 */
@Injectable({ providedIn: 'root' })
export class LyricsEditor {
  private readonly api = inject(LyricsApi);
  private readonly auth = inject(AuthStore);
  private readonly downloads = inject(DownloadStore);
  private readonly lyrics = inject(LyricsService);
  private readonly player = inject(PlayerService);
  private readonly toast = inject(ToastService);

  /** The API's rule: creators edit songs whose main artists are all theirs, admins every song. */
  canEdit(track: Track): boolean {
    const user = this.auth.user();
    if (!user || !canUploadMusic(user)) {
      return false;
    }
    return user.role.toLowerCase() === 'admin' || (!!track.ownerIds?.length && track.ownerIds.every((id) => id === user.id));
  }

  /** The song's lyrics as they are now, or `null`. */
  load(track: Track): Observable<TrackLyrics | null> {
    return this.api.lyrics(track.id);
  }

  /** Lyrics somebody else wrote down for the song, or `null`. Nothing is saved. */
  find(track: Track): Observable<TrackLyrics | null> {
    return this.api.suggestion(track.id).pipe(this.errors());
  }

  save(track: Track, lines: readonly LyricsLine[]): Observable<void> {
    const synced = lines.some((line) => line.startMs !== null);
    return this.api.update(track.id, lines).pipe(this.changed(track, { synced, lines, provider: null }, 'Lyrics saved.'));
  }

  remove(track: Track): Observable<void> {
    return this.api.delete(track.id).pipe(this.changed(track, null, 'Lyrics removed.'));
  }

  private changed(track: Track, lyrics: TrackLyrics | null, message: string): MonoTypeOperatorFunction<void> {
    return (request) =>
      request.pipe(
        tap(() => {
          void this.downloads.updateLyrics(new Map([[track.id, lyrics]]));
          if (this.player.track()?.id === track.id) {
            this.lyrics.reload();
          }
          this.toast.show(message);
        }),
        this.errors(),
      );
  }

  private errors<T>(): MonoTypeOperatorFunction<T> {
    return catchError((error: unknown) => {
      throw toApiError(error);
    });
  }
}
