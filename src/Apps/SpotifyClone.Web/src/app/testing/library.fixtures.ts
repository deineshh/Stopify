import { HttpRequest } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';

/** Your Library's two requests: the user's playlists and the ones they collaborate on. */
export const isOwnPlaylistsRequest = (req: HttpRequest<unknown>) =>
  req.url === '/api/v1/me/playlists' && !req.params.has('type');
export const isCollaborativePlaylistsRequest = (req: HttpRequest<unknown>) =>
  req.url === '/api/v1/playlists' && req.params.has('collaboratorIds');
/** `LikedSongs` looking up the user's Liked Songs system playlist. */
export const isLikedSongsRequest = (req: HttpRequest<unknown>) =>
  req.url === '/api/v1/me/playlists' && req.params.get('type') === 'LikedTracks';

/**
 * Answers one load of Your Library (and the Liked Songs lookup, with "none", if it's pending:
 * a test about Liked Songs answers it itself first).
 */
export function flushLibrary(http: HttpTestingController, own: object[] = [], collaborative: object[] = []): void {
  flushLikedSongsLookup(http);
  http.expectOne(isCollaborativePlaylistsRequest).flush(collaborative);
  http.expectOne(isOwnPlaylistsRequest).flush(own);
}

/** Answers every pending library load with empty lists (when a test doesn't care about the library). */
export function flushAnyLibrary(http: HttpTestingController): void {
  flushLikedSongsLookup(http);
  for (const req of http.match(isCollaborativePlaylistsRequest)) {
    req.flush([]);
  }
  for (const req of http.match(isOwnPlaylistsRequest)) {
    req.flush([]);
  }
}

/** Answers a pending Liked Songs lookup with the given playlist, or none. */
export function flushLikedSongsLookup(http: HttpTestingController, playlist: object | null = null): void {
  for (const req of http.match(isLikedSongsRequest)) {
    req.flush(playlist ? [playlist] : []);
  }
}
