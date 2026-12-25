export type LibraryFilter = 'playlists' | 'artists' | 'albums' | 'downloaded';

/** The filter chips of Your Library. */
export const LIBRARY_FILTERS: readonly { id: LibraryFilter; label: string }[] = [
  { id: 'playlists', label: 'Playlists' },
  { id: 'artists', label: 'Artists' },
  { id: 'albums', label: 'Albums' },
  { id: 'downloaded', label: 'Downloaded' },
];

export type LibrarySort = 'recents' | 'alphabetical' | 'creator';

/** The "Sort by" menu of Your Library. */
export const LIBRARY_SORTS: readonly { id: LibrarySort; label: string }[] = [
  { id: 'recents', label: 'Recents' },
  { id: 'alphabetical', label: 'Alphabetical' },
  { id: 'creator', label: 'Creator' },
];

export interface LibraryItem {
  id: string;
  title: string;
  kind: 'playlist' | 'artist' | 'album';
  /** "Album", "Single" or "EP" (albums only). */
  albumType?: string;
  /** Library items without artwork show the solid placeholder tile. */
  cover?: string;
  /** When the user added it (or the playlist was made), in milliseconds since 1970. */
  addedAt: number;
  /** Second line after the kind: the playlist's owner or the album's artists. */
  subtitle?: string;
  link: readonly string[];
  /** The signed-in user owns it, so they may edit, delete and add songs. */
  owned?: boolean;
  /** Someone else's playlist the user collaborates on: they may add, remove and reorder songs. */
  collaborative?: boolean;
  /** Someone else's playlist the user saved. */
  saved?: boolean;
  isPublic?: boolean;
  description?: string | null;
  /** The cover is an uploaded photo. */
  hasCustomCover?: boolean;
  /** The Liked Songs system playlist: pinned, its own cover, can't be renamed or deleted. */
  likedSongs?: boolean;
}

/** Liked Songs' cover everywhere (the API gives it none of its own). */
export const LIKED_SONGS_COVER = '/assets/images/liked-songs.svg';
