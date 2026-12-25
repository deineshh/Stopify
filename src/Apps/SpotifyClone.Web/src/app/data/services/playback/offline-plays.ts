import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { PlaybackApi } from '../../api/playback-api';
import { OfflinePlayDto } from '../../api/playback.dtos';
import { DownloadStorage } from '../downloads/download-storage';

/** The most the API takes at once. */
const MAX_PLAYS = 500;

/**
 * Songs listened to without a connection. The API gets to know about them later, for what's
 * recently played, what's popular and the user's mixes.
 */
@Injectable({ providedIn: 'root' })
export class OfflinePlays {
  private readonly storage = inject(DownloadStorage);
  private readonly api = inject(PlaybackApi);

  /** Returns the play's id. */
  record(play: Pick<OfflinePlayDto, 'trackId' | 'contextType' | 'contextExternalId'>): string {
    const { trackId, contextType, contextExternalId } = play;
    const id = crypto.randomUUID();
    void this.storage.savePlay({ id, trackId, contextType, contextExternalId, playedAtUtc: new Date().toISOString() });
    return id;
  }

  async forget(id: string): Promise<void> {
    await this.storage.deletePlays([id]);
  }

  /** What doesn't arrive stays for the next time. One that arrives twice (by its id) counts once. */
  async send(): Promise<void> {
    if (!this.storage.supported) {
      return;
    }
    const plays = await this.storage.loadPlays();
    for (let start = 0; start < plays.length; start += MAX_PLAYS) {
      const batch = plays.slice(start, start + MAX_PLAYS);
      try {
        await firstValueFrom(this.api.recordPlays(batch), { defaultValue: undefined });
      } catch (error) {
        if (toApiError(error).status !== 400) {
          return;
        }
        // Refused, and it would be again.
      }
      await this.storage.deletePlays(batch.map((play) => play.id));
    }
  }
}
