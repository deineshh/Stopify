import { DestroyRef, Injectable, InjectionToken, PLATFORM_ID, effect, inject, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Observable, Subject, defer, filter, fromEvent, map, of, race, take, timer } from 'rxjs';
import { API_BASE_URL } from '@core/api/api.config';
import { AuthStore } from '@core/auth/auth.store';
import { DEVICE_ID } from './device-id';
import { DEVICE_INFO, DeviceInfo } from './device-info';

/** The part of a SignalR `HubConnection` this app uses. */
export interface HubConnectionLike {
  /** Server-sent arguments arrive untyped; handlers narrow them themselves. */
  on(method: string, handler: (...args: unknown[]) => void): void;
  start(): Promise<void>;
  stop(): Promise<void>;
}

export type HubConnectionFactory = (url: string, accessToken: () => string) => Promise<HubConnectionLike>;

/** Builds the SignalR connection; `@microsoft/signalr` is only downloaded once someone signs in. */
export const HUB_CONNECTION_FACTORY = new InjectionToken<HubConnectionFactory>('HUB_CONNECTION_FACTORY', {
  providedIn: 'root',
  factory: () => async (url, accessToken) => {
    const signalR = await import('@microsoft/signalr');
    return new signalR.HubConnectionBuilder()
      .withUrl(url, { accessTokenFactory: accessToken })
      .withAutomaticReconnect()
      // The hub is optional (see PlaybackSignals): failures are retried quietly instead of logged.
      .configureLogging(signalR.LogLevel.None)
      .build();
  },
});

/** Connects the tabs of this browser, which are one device for the API. Null where there are none (or in old browsers). */
export const TABS_CHANNEL = new InjectionToken<BroadcastChannel | null>('TABS_CHANNEL', {
  providedIn: 'root',
  factory: () =>
    isPlatformBrowser(inject(PLATFORM_ID)) && typeof BroadcastChannel === 'function'
      ? new BroadcastChannel('stopify.playback')
      : null,
});

/** `started`: this tab plays now; `who`: is anyone playing?; `me`: the answer. */
type TabMessage = 'started' | 'who' | 'me';
/** Tabs answer at once, unless none of them plays. */
const TABS_ANSWER_MS = 300;

const HUB_PATH = '/hubs/streaming';
/** Waits before retrying a failed first connection (automatic reconnect only covers drops later on). */
const RETRY_DELAYS_MS = [2_000, 10_000, 30_000];

/**
 * Listens to the Streaming hub while signed in, which also makes this browser a device that
 * playback can move to. Playback still works without the connection; it only means this tab and
 * the user's other devices don't hear about each other.
 */
@Injectable({ providedIn: 'root' })
export class PlaybackSignals {
  private readonly auth = inject(AuthStore);
  private readonly createConnection = inject(HUB_CONNECTION_FACTORY);
  private readonly tabs = inject(TABS_CHANNEL);
  private readonly url = hubUrl(inject(API_BASE_URL), inject(DEVICE_ID), inject(DEVICE_INFO));

  /** Another device took over playback, or another tab. */
  readonly stop = new Subject<'device' | 'tab'>();
  /** Playback was moved here from another device. */
  readonly start = new Subject<void>();
  /** One of the user's devices came or went, or playback moved. */
  readonly devicesChanged = new Subject<void>();
  /** Another tab wants to know if one plays: answer with `answerTab` if this one does. */
  readonly tabAsked = new Subject<void>();

  private connection: HubConnectionLike | null = null;
  /** Bumped on every sign-in/out so a slow, outdated connect gives up. */
  private generation = 0;
  private retryTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) {
      return;
    }
    effect(() => {
      const userId = this.auth.user()?.id;
      untracked(() => {
        const generation = ++this.generation;
        this.close();
        if (userId) {
          void this.connect(generation, 0);
        }
      });
    });
    const onTabMessage = ({ data }: MessageEvent<TabMessage>) => {
      if (data === 'started') {
        this.stop.next('tab');
      } else if (data === 'who') {
        this.tabAsked.next();
      }
    };
    this.tabs?.addEventListener('message', onTabMessage);
    inject(DestroyRef).onDestroy(() => {
      this.generation++;
      this.close();
      this.tabs?.removeEventListener('message', onTabMessage);
    });
  }

  /** This tab plays now: the others stop. */
  announcePlaying(): void {
    this.tellTabs('started');
  }

  answerTab(): void {
    this.tellTabs('me');
  }

  /** Whether another tab of this browser is playing. */
  anotherTabPlays(): Observable<boolean> {
    const tabs = this.tabs;
    if (!tabs) {
      return of(false);
    }
    const answer = fromEvent<MessageEvent<TabMessage>>(tabs, 'message').pipe(
      filter(({ data }) => data === 'me'),
      map(() => true),
    );
    return defer(() => {
      this.tellTabs('who');
      return race(answer, timer(TABS_ANSWER_MS).pipe(map(() => false))).pipe(take(1));
    });
  }

  private tellTabs(message: TabMessage): void {
    this.tabs?.postMessage(message);
  }

  private async connect(generation: number, attempt: number): Promise<void> {
    try {
      const connection = await this.createConnection(this.url, () => this.auth.accessToken() ?? '');
      if (generation !== this.generation) {
        return;
      }
      connection.on('ReceiveStopPlayback', () => this.stop.next('device'));
      connection.on('ReceiveStartPlayback', () => this.start.next());
      connection.on('ReceiveDevicesChanged', () => this.devicesChanged.next());
      this.connection = connection;
      await connection.start();
    } catch {
      if (generation === this.generation && attempt < RETRY_DELAYS_MS.length) {
        this.connection = null;
        this.retryTimer = setTimeout(() => void this.connect(generation, attempt + 1), RETRY_DELAYS_MS[attempt]);
      }
    }
  }

  private close(): void {
    clearTimeout(this.retryTimer);
    const connection = this.connection;
    this.connection = null;
    void connection?.stop().catch(() => undefined);
  }
}

function hubUrl(baseUrl: string, deviceId: string, { name, type }: DeviceInfo): string {
  const params = Object.entries({ deviceId, deviceName: name, deviceType: type })
    .map(([key, value]) => `${key}=${encodeURIComponent(value)}`)
    .join('&');
  return `${baseUrl.replace(/\/$/, '')}${HUB_PATH}?${params}`;
}
