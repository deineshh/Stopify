import { DestroyRef, Injectable, PLATFORM_ID, effect, inject, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Subject } from 'rxjs';
import { API_BASE_URL } from '@core/api/api.config';
import { AuthStore } from '@core/auth/auth.store';
import { canUploadMusic } from '@core/auth/auth.guards';
import { HUB_CONNECTION_FACTORY, HubConnectionLike } from '@core/playback/playback-signals';

const HUB_PATH = '/hubs/ingestion';
/** Waits before retrying a failed first connection (automatic reconnect only covers drops later on). */
const RETRY_DELAYS_MS = [2_000, 10_000, 30_000];

/**
 * Listens to the Ingestion hub while a creator or admin is signed in. Created the first time an
 * upload page needs it, so listeners never open this connection.
 *
 * The hub only says *what* changed (`ImportPreviewUpdated(previewId)`, `ImportBatchUpdated(batchId)`);
 * pages fetch the new state themselves, and poll as a fallback while the connection is down.
 */
@Injectable({ providedIn: 'root' })
export class IngestionSignals {
  private readonly auth = inject(AuthStore);
  private readonly createConnection = inject(HUB_CONNECTION_FACTORY);
  private readonly url = `${inject(API_BASE_URL).replace(/\/$/, '')}${HUB_PATH}`;

  /** Id of a preview whose links were read further. */
  readonly previewUpdated = new Subject<string>();
  /** Id of an import batch that moved on. */
  readonly batchUpdated = new Subject<string>();

  private connection: HubConnectionLike | null = null;
  private connected = false;
  /** Bumped on every sign-in/out so a slow, outdated connect gives up. */
  private generation = 0;
  private retryTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) {
      return;
    }
    effect(() => {
      const user = this.auth.user();
      const userId = canUploadMusic(user) ? user?.id : undefined;
      untracked(() => {
        const generation = ++this.generation;
        this.close();
        if (userId) {
          void this.connect(generation, 0);
        }
      });
    });
    inject(DestroyRef).onDestroy(() => {
      this.generation++;
      this.close();
    });
  }

  /** False while the hub is unreachable: pages then poll instead. */
  get isConnected(): boolean {
    return this.connected;
  }

  private async connect(generation: number, attempt: number): Promise<void> {
    try {
      const connection = await this.createConnection(this.url, () => this.auth.accessToken() ?? '');
      if (generation !== this.generation) {
        return;
      }
      connection.on('ImportPreviewUpdated', (id) => this.previewUpdated.next(String(id)));
      connection.on('ImportBatchUpdated', (id) => this.batchUpdated.next(String(id)));
      this.connection = connection;
      await connection.start();
      this.connected = generation === this.generation;
    } catch {
      if (generation === this.generation && attempt < RETRY_DELAYS_MS.length) {
        this.connection = null;
        this.retryTimer = setTimeout(() => void this.connect(generation, attempt + 1), RETRY_DELAYS_MS[attempt]);
      }
    }
  }

  private close(): void {
    clearTimeout(this.retryTimer);
    this.connected = false;
    const connection = this.connection;
    this.connection = null;
    void connection?.stop().catch(() => undefined);
  }
}
