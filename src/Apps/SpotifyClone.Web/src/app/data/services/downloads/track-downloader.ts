import { Injectable, inject } from '@angular/core';
import { AudioCache } from '@core/playback/audio-cache';
import { DownloadedTrack } from '../../models/download.models';
import { hlsFiles } from './hls-files';

/** Files of a song that are downloaded at the same time. */
const PARALLEL_FILES = 4;

/** The storage doesn't have the song (any more). */
export class SongUnavailableError extends Error {}

/** Copies the files of a song to this device. */
@Injectable({ providedIn: 'root' })
export class TrackDownloader {
  private readonly cache = inject(AudioCache);

  /**
   * Files that are here already (from a try that was interrupted) aren't downloaded again. The
   * playlist is kept last, so a song with a playlist is complete.
   */
  async download(source: string, onProgress: (share: number) => void, signal: AbortSignal): Promise<Omit<DownloadedTrack, 'id'>> {
    const playlist = await this.fetch(source, signal);
    const files = hlsFiles(await playlist.text(), source);
    const left = [...files];
    let bytes = playlist.size;

    const next = async (): Promise<void> => {
      for (let file = left.shift(); file; file = left.shift()) {
        const size = await this.keep(file, signal);
        bytes += size; // Not in one line: the others add theirs in the meantime.
        onProgress((files.length - left.length) / files.length);
      }
    };
    try {
      await Promise.all(Array.from({ length: PARALLEL_FILES }, next));
    } finally {
      left.length = 0; // One failed: the others stop too.
    }
    await this.cache.put(source, playlist);
    return { source, files: [source, ...files], bytes };
  }

  /** Returns its size. */
  private async keep(url: string, signal: AbortSignal): Promise<number> {
    const kept = await this.cache.match(url);
    if (kept) {
      return (await kept.blob()).size;
    }
    const content = await this.fetch(url, signal);
    await this.cache.put(url, content);
    return content.size;
  }

  private async fetch(url: string, signal: AbortSignal): Promise<Blob> {
    const response = await fetch(url, { signal });
    if (response.status === 403 || response.status === 404) {
      throw new SongUnavailableError(url); // Object storage says 403 for files that don't exist.
    }
    if (!response.ok) {
      throw new TypeError(`${response.status} ${url}`); // Like a lost connection: try again later.
    }
    return response.blob();
  }
}
