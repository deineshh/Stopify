import { HUB_CONNECTION_FACTORY, HubConnectionLike } from '@core/playback/playback-signals';

/** A SignalR connection that never touches the network; `emit` plays the server's part. */
export class FakeHubConnection implements HubConnectionLike {
  readonly handlers = new Map<string, (...args: unknown[]) => void>();
  started = false;
  stopped = false;

  constructor(
    readonly url: string,
    readonly accessToken: () => string,
    private readonly online: boolean,
    private readonly reachable: boolean,
  ) {}

  on(method: string, handler: (...args: unknown[]) => void): void {
    this.handlers.set(method, handler);
  }

  /** `emit('reconnecting')` and `emit('reconnected')` for a lost connection. */
  onreconnecting(handler: () => void): void {
    this.on('reconnecting', handler);
  }

  onreconnected(handler: () => void): void {
    this.on('reconnected', handler);
  }

  async start(): Promise<void> {
    this.started = true;
    if (!this.reachable) {
      throw new Error('Failed to negotiate');
    }
    if (!this.online) {
      await new Promise(() => undefined);
    }
  }

  async stop(): Promise<void> {
    this.stopped = true;
  }

  emit(method: string, ...args: unknown[]): void {
    this.handlers.get(method)?.(...args);
  }
}

/**
 * By default it never gets online (it only relays what a test emits): an online device looks for
 * the others and says how loud it is. Without `reachable` a new connection fails.
 */
export function fakeHub({ online = false, reachable = true } = {}) {
  const connections: FakeHubConnection[] = [];
  const hub = {
    connections,
    reachable,
    latest: () => connections.at(-1),
    provider: {
      provide: HUB_CONNECTION_FACTORY,
      useValue: async (url: string, accessToken: () => string) => {
        const connection = new FakeHubConnection(url, accessToken, online, hub.reachable);
        connections.push(connection);
        return connection;
      },
    },
  };
  return hub;
}
