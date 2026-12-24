import { TestBed } from '@angular/core/testing';
import { IngestionSignals } from './ingestion-signals';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { fakeHub } from '../../testing/hub.fake';

describe('IngestionSignals', () => {
  function setup(role: string) {
    const auth = mockAuthStore('authenticated', { ...TEST_USER, role });
    const hub = fakeHub({ online: true });
    TestBed.configureTestingModule({ providers: [auth.provider, hub.provider] });
    const signals = TestBed.inject(IngestionSignals);
    TestBed.tick();
    return { signals, hub, auth };
  }

  const flush = () => new Promise((resolve) => setTimeout(resolve));

  it("doesn't connect for listeners", async () => {
    const { hub } = setup('listener');
    await flush();
    expect(hub.connections).toEqual([]);
  });

  it('connects creators to the ingestion hub and relays updates with their ids', async () => {
    const { signals, hub } = setup('creator');
    await flush();
    const connection = hub.latest()!;
    expect(connection.url).toBe('/hubs/ingestion');
    expect(signals.isConnected).toBe(true);

    const previews = vi.fn();
    const batches = vi.fn();
    signals.previewUpdated.subscribe(previews);
    signals.batchUpdated.subscribe(batches);
    connection.emit('ImportPreviewUpdated', 'p1');
    connection.emit('ImportBatchUpdated', 'b1');
    expect(previews).toHaveBeenCalledWith('p1');
    expect(batches).toHaveBeenCalledWith('b1');
  });

  it('disconnects on sign-out', async () => {
    const { signals, hub, auth } = setup('admin');
    await flush();
    auth.mock.logout();
    TestBed.tick();
    expect(hub.latest()!.stopped).toBe(true);
    expect(signals.isConnected).toBe(false);
  });
});
