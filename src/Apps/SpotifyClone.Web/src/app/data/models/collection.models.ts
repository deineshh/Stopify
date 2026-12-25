import { EntityRef, Genre, MediaShelf, Track } from './catalog.models';
import { Collaborator, PlaylistRef } from './playlist.models';

/** Something that's played as a whole, for its menu. */
export interface CollectionRef {
  kind: 'album' | 'artist' | 'playlist' | 'mix';
  id: string;
  name: string;
  /** An album's. */
  artists?: readonly EntityRef[];
  /** One of the user's own playlists, which they may change (looked up in Your Library if it's not given). */
  own?: PlaylistRef;
}

/** A user playlist, ready to render. */
export interface PlaylistView {
  id: string;
  title: string;
  description: string | null;
  cover: string;
  /** The cover is an uploaded photo rather than the one made from the songs. */
  hasCustomCover: boolean;
  isPublic: boolean;
  ownerId: string;
  ownerName: string | null;
  tracks: readonly Track[];
  /** Every song id in the playlist's order, including songs that no longer load (not in `tracks`). */
  trackIds: readonly string[];
  collaborators: readonly Collaborator[];
  totalDurationSeconds: number;
}

export interface AlbumView {
  id: string;
  title: string;
  /** "Album", "Single" or "EP". */
  typeLabel: string;
  cover: string;
  artists: readonly EntityRef[];
  releaseDate: string | null;
  tracks: readonly Track[];
  totalDurationSeconds: number;
  /** Other releases by the main artist. */
  moreBy: MediaShelf | null;
}

/** A genre's or a mood's page. */
export interface GenreView extends Genre {
  popularTracks: readonly Track[];
  shelves: readonly MediaShelf[];
}

export interface ArtistView {
  id: string;
  name: string;
  bio: string | null;
  avatar: string;
  verified: boolean;
  popularTracks: readonly Track[];
  discography: MediaShelf | null;
}
