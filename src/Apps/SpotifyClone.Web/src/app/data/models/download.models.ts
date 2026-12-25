import { AlbumView, PlaylistView } from './collection.models';

/** 128 or 192 kbit/s. */
export type DownloadQuality = 'normal' | 'high';

/** What can be downloaded. */
export interface DownloadRef {
  kind: 'album' | 'playlist';
  id: string;
}

/** An album or a playlist that's kept on this device, as its page last showed it. */
export type DownloadedCollection = DownloadRef & { addedAt: number } & (
    | { kind: 'album'; view: AlbumView }
    | {
        kind: 'playlist';
        view: PlaylistView;
        /** The user's Liked Songs. */
        likedSongs: boolean;
      }
  );

/** A song that's on this device, whichever albums and playlists it's in. */
export interface DownloadedTrack {
  id: string;
  /** Its HLS playlist. */
  source: string;
  /** Every file it needs, the playlist too. */
  files: readonly string[];
  bytes: number;
}

export interface DownloadStatus {
  /** `waiting`: it goes on once there's a connection (or space, or Premium) again. */
  state: 'done' | 'downloading' | 'waiting';
  /** 0–1. */
  progress: number;
}
