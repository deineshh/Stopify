import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

const CACHE_NAME = 'stopify.audio';

/** The files of downloaded songs on this device, by their address (`/audio/…`). */
@Injectable({ providedIn: 'root' })
export class AudioCache {
  /** Browsers only have it on HTTPS and on localhost. */
  readonly supported = isPlatformBrowser(inject(PLATFORM_ID)) && 'caches' in globalThis;

  async match(url: string): Promise<Response | undefined> {
    return this.supported ? (await this.open()).match(url) : undefined;
  }

  /** Fails with a `QuotaExceededError` when the device is full. */
  async put(url: string, content: Blob): Promise<void> {
    await (await this.open()).put(url, new Response(content));
  }

  async delete(urls: Iterable<string>): Promise<void> {
    const cache = await this.open();
    await Promise.all([...urls].map((url) => cache.delete(url)));
  }

  /** Deletes everything except these files. */
  async keepOnly(urls: ReadonlySet<string>): Promise<void> {
    const cache = await this.open();
    const others = (await cache.keys()).filter((request) => !urls.has(new URL(request.url).pathname));
    await Promise.all(others.map((request) => cache.delete(request)));
  }

  async clear(): Promise<void> {
    await globalThis.caches.delete(CACHE_NAME);
  }

  private open(): Promise<Cache> {
    return globalThis.caches.open(CACHE_NAME);
  }
}
