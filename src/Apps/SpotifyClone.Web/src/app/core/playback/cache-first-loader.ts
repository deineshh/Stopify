import type { HlsConfig, Loader, LoaderCallbacks, LoaderConfiguration, LoaderContext } from 'hls.js';
import { AudioCache } from './audio-cache';

type LoaderClass = HlsConfig['loader'];

/**
 * A loader for hls.js that takes the files of a downloaded song from the cache. One that's
 * missing (the browser may delete files when the device is full) comes from the network.
 */
export function cacheFirstLoader(NetworkLoader: LoaderClass, cache: Pick<AudioCache, 'match'>): LoaderClass {
  return class CacheFirstLoader implements Loader<LoaderContext> {
    private readonly network: Loader<LoaderContext>;
    private stopped = false;
    context: LoaderContext | null = null;

    constructor(config: HlsConfig) {
      this.network = new NetworkLoader(config);
    }

    get stats() {
      return this.network.stats;
    }

    load(context: LoaderContext, config: LoaderConfiguration, callbacks: LoaderCallbacks<LoaderContext>): void {
      this.context = context;
      const start = performance.now();
      this.read(context).then(
        (data) => {
          if (this.stopped) {
            return;
          }
          if (data === null) {
            this.network.load(context, config, callbacks);
            return;
          }
          const { stats } = this;
          stats.loading = { start, first: start, end: performance.now() };
          stats.loaded = stats.total = typeof data === 'string' ? data.length : data.byteLength;
          callbacks.onSuccess({ url: context.url, data, code: 200 }, stats, context, null);
        },
        () => (this.stopped ? undefined : this.network.load(context, config, callbacks)),
      );
    }

    abort(): void {
      this.stopped = true;
      this.network.abort();
    }

    destroy(): void {
      this.stopped = true;
      this.context = null;
      this.network.destroy();
    }

    private async read({ url, responseType }: LoaderContext): Promise<string | ArrayBuffer | null> {
      const response = await cache.match(url);
      if (!response) {
        return null;
      }
      return responseType === 'arraybuffer' ? response.arrayBuffer() : response.text();
    }
  };
}
