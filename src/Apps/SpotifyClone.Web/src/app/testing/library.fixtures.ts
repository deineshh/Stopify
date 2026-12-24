import { HttpRequest } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';

/** Your Library's playlist requests: the user's playlists and the ones they collaborate on. */
export const isOwnPlaylistsRequest = (req: HttpRequest<unknown>) =>
  req.url === '/api/v1/me/playlists' && !req.params.has('type');
export const isCollaborativePlaylistsRequest = (req: HttpRequest<unknown>) =>
  req.url === '/api/v1/playlists' && req.params.has('collaboratorIds');
/** `LikedSongs` looking up the user's Liked Songs system playlist. */
export const isLikedSongsRequest = (req: HttpRequest<unknown>) =>
  req.url === '/api/v1/me/playlists' && req.params.get('type') === 'LikedTracks';

/** The artists the user follows and the albums and playlists they saved. */
export const isFollowedArtistsRequest = (req: HttpRequest<unknown>) =>
  req.method === 'GET' && req.url === '/api/v1/me/following/artists';
export const isSavedAlbumsRequest = (req: HttpRequest<unknown>) => req.method === 'GET' && req.url === '/api/v1/me/albums';
export const isSavedPlaylistsRequest = (req: HttpRequest<unknown>) =>
  req.method === 'GET' && req.url === '/api/v1/me/playlists/saved';

/** What the user played last ("Recents"). */
export const isHistoryRequest = (req: HttpRequest<unknown>) => req.url === '/api/v1/me/playback/history';

/**
 * Answers one load of Your Library (and the Liked Songs lookup, with "none", if it's pending:
 * a test about Liked Songs answers it itself first). The artists, albums and saved playlists come
 * back empty; answer them first with `flushLibraryEntries` to have some.
 */
export function flushLibrary(http: HttpTestingController, own: object[] = [], collaborative: object[] = []): void {
  flushLikedSongsLookup(http);
  flushLibraryEntries(http);
  http.expectOne(isCollaborativePlaylistsRequest).flush(collaborative);
  http.expectOne(isOwnPlaylistsRequest).flush(own);
}

/** Answers every pending library load with empty lists (when a test doesn't care about the library). */
export function flushAnyLibrary(http: HttpTestingController): void {
  flushLikedSongsLookup(http);
  flushLibraryEntries(http);
  for (const req of http.match(isCollaborativePlaylistsRequest)) {
    req.flush([]);
  }
  for (const req of http.match(isOwnPlaylistsRequest)) {
    req.flush([]);
  }
}

/**
 * Answers the pending loads of the followed artists and the saved albums and playlists (their API
 * DTOs), and what sorts them: nothing was played yet.
 */
export function flushLibraryEntries(
  http: HttpTestingController,
  artists: object[] = [],
  albums: object[] = [],
  playlists: object[] = [],
): void {
  for (const req of http.match(isFollowedArtistsRequest)) {
    req.flush(artists.map((artist) => ({ artist, followedAtUtc: '2026-12-24T10:00:00Z' })));
  }
  for (const req of http.match(isSavedAlbumsRequest)) {
    req.flush(albums.map((album) => ({ album, savedAtUtc: '2026-12-24T10:00:00Z' })));
  }
  for (const req of http.match(isSavedPlaylistsRequest)) {
    req.flush(playlists.map((playlist) => ({ playlist, savedAtUtc: '2026-12-24T10:00:00Z' })));
  }
  for (const req of [...http.match(isHistoryRequest), ...http.match('/api/v1/me/playback')]) {
    req.flush(null);
  }
}

/** Answers a pending Liked Songs lookup with the given playlist, or none. */
export function flushLikedSongsLookup(http: HttpTestingController, playlist: object | null = null): void {
  for (const req of http.match(isLikedSongsRequest)) {
    req.flush(playlist ? [playlist] : []);
  }
}
