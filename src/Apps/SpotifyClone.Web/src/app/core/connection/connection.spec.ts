import { TestBed } from '@angular/core/testing';
import { Connection } from './connection';

describe('Connection', () => {
  const fetch = vi.fn<typeof globalThis.fetch>();

  function setup() {
    vi.useFakeTimers();
    vi.stubGlobal('fetch', fetch);
    return TestBed.inject(Connection);
  }

  /** Lets the answer of a request arrive. */
  const settle = () => vi.advanceTimersByTimeAsync(0);

  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
    fetch.mockReset();
  });

  it('asks the API until it answers again', async () => {
    const connection = setup();
    expect(connection.online()).toBe(true);
    const back = vi.fn();

    connection.lost();
    connection.whenOnline().subscribe(back);
    TestBed.tick();
    expect(connection.online()).toBe(false);

    fetch.mockRejectedValueOnce(new TypeError('Failed to fetch'));
    await vi.advanceTimersByTimeAsync(15_000);
    // The service worker's or a proxy's answer isn't the API's.
    fetch.mockResolvedValueOnce(new Response(null, { status: 504 }));
    await vi.advanceTimersByTimeAsync(15_000);
    expect(connection.online()).toBe(false);
    expect(back).not.toHaveBeenCalled();

    fetch.mockResolvedValueOnce(new Response('Healthy'));
    await vi.advanceTimersByTimeAsync(15_000);
    TestBed.tick();
    expect(fetch).toHaveBeenLastCalledWith('/api/v1/health', expect.anything());
    expect(connection.online()).toBe(true);
    expect(back).toHaveBeenCalledTimes(1);

    await vi.advanceTimersByTimeAsync(60_000);
    expect(fetch).toHaveBeenCalledTimes(3);
  });

  it("checks what the browser says: the API may be on this device, or the network may not have it", async () => {
    const connection = setup();
    fetch.mockResolvedValueOnce(new Response('Healthy'));
    window.dispatchEvent(new Event('offline'));
    await settle();
    expect(connection.online()).toBe(true);

    fetch.mockRejectedValue(new TypeError('Failed to fetch'));
    window.dispatchEvent(new Event('offline'));
    await settle();
    expect(connection.online()).toBe(false);
    window.dispatchEvent(new Event('online'));
    await settle();
    expect(connection.online()).toBe(false);
  });

  it('is back with any answer from the API', () => {
    const connection = setup();
    connection.lost();
    connection.reached();
    expect(connection.online()).toBe(true);
  });
});
