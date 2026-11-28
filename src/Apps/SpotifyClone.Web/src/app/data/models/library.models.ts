export type LibraryFilter = 'playlists' | 'artists';

export interface LibraryItem {
  id: string;
  title: string;
  kind: 'playlist' | 'artist';
  /** Library items without artwork show the solid placeholder tile. */
  cover?: string;
  /** Second line after the kind, e.g. the playlist owner. */
  subtitle?: string;
  link: readonly string[];
  /** The signed-in user owns it, so they may edit, delete and add songs. */
  owned?: boolean;
  /** Someone else's playlist the user collaborates on: they may add, remove and reorder songs. */
  collaborative?: boolean;
  isPublic?: boolean;
  description?: string | null;
  /** The cover is an uploaded photo. */
  hasCustomCover?: boolean;
  /** The Liked Songs system playlist: pinned, its own cover, can't be renamed or deleted. */
  likedSongs?: boolean;
}

/** Liked Songs' cover everywhere (the API gives it none of its own). */
export const LIKED_SONGS_COVER = '/assets/images/liked-songs.svg';
