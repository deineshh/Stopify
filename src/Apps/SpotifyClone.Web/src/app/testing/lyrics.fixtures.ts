import { HttpRequest } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';

export const isLyricsRequest = (req: HttpRequest<unknown>) => req.method === 'GET' && req.url.endsWith('/lyrics');

/** API DTO of synced lyrics: a pause, then a line at 10, 20 and 30 seconds. */
export const syncedLyricsDto = (trackId = 't1') => ({
  trackId,
  isSynced: true,
  provider: null as string | null,
  lines: [
    { text: '', startMs: 0 },
    { text: 'First line', startMs: 10_000 },
    { text: 'Second line', startMs: 20_000 },
    { text: 'Third line', startMs: 30_000 },
  ],
});

/** API DTO of lyrics without times. */
export const plainLyricsDto = (trackId = 't1') => ({
  trackId,
  isSynced: false,
  provider: null as string | null,
  lines: ['First line', '', 'Second line'].map((text) => ({ text, startMs: null })),
});

/** Answers pending loads of a song's lyrics with the given ones, or none (204). */
export function flushLyrics(http: HttpTestingController, lyrics: object | null = null): void {
  for (const req of http.match(isLyricsRequest)) {
    req.flush(lyrics, lyrics ? {} : { status: 204, statusText: 'No Content' });
  }
}
