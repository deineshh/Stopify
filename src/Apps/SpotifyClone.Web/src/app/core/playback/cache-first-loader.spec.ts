import type { HlsConfig, LoaderCallbacks, LoaderConfiguration, LoaderContext } from 'hls.js';
import { cacheFirstLoader } from './cache-first-loader';

describe('cacheFirstLoader', () => {
  const network = { load: vi.fn(), abort: vi.fn(), destroy: vi.fn() };
  class NetworkLoader {
    readonly stats = { loading: { start: 0, first: 0, end: 0 }, loaded: 0, total: 0 };
    readonly context = null;
    readonly load = network.load;
    readonly abort = network.abort;
    readonly destroy = network.destroy;
  }

  function setup(files: Record<string, string>) {
    vi.clearAllMocks();
    const cache = { match: vi.fn(async (url: string) => (url in files ? new Response(files[url]) : undefined)) };
    const LoaderClass = cacheFirstLoader(NetworkLoader as unknown as HlsConfig['loader'], cache);
    const loader = new LoaderClass({} as HlsConfig);
    const callbacks = { onSuccess: vi.fn(), onError: vi.fn(), onTimeout: vi.fn() };
    const load = async (url: string, responseType = '') => {
      loader.load({ url, responseType } as LoaderContext, {} as LoaderConfiguration, callbacks as unknown as LoaderCallbacks<LoaderContext>);
      await new Promise((resolve) => setTimeout(resolve));
    };
    return { loader, load, callbacks };
  }

  it('answers with the downloaded file', async () => {
    const { load, callbacks } = setup({ '/audio/1/media_1.m3u8': '#EXTM3U' });
    await load('/audio/1/media_1.m3u8');
    const [response, stats] = callbacks.onSuccess.mock.calls[0];
    expect(response.data).toBe('#EXTM3U');
    expect(stats.loaded).toBe(7);
    expect(stats.loading.end).toBeGreaterThan(0);
    expect(network.load).not.toHaveBeenCalled();
  });

  it('gives hls.js the bytes of a piece of the song', async () => {
    const { load, callbacks } = setup({ '/audio/1/1/chunk_001.m4s': 'abc' });
    await load('/audio/1/1/chunk_001.m4s', 'arraybuffer');
    expect(callbacks.onSuccess.mock.calls[0][0].data.byteLength).toBe(3);
  });

  it('asks the network for a file that is missing', async () => {
    const { load, callbacks } = setup({});
    await load('/audio/1/1/chunk_002.m4s');
    expect(network.load).toHaveBeenCalledTimes(1);
    expect(callbacks.onSuccess).not.toHaveBeenCalled();
  });

  it('stays quiet once it was stopped', async () => {
    const { loader, load, callbacks } = setup({ '/a': 'a' });
    loader.abort();
    await load('/a');
    await load('/b');
    expect(callbacks.onSuccess).not.toHaveBeenCalled();
    expect(network.load).not.toHaveBeenCalled();
  });
});
