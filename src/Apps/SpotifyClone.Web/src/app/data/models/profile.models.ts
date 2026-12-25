import { MediaCard, Track } from './catalog.models';

/** What everyone can see of a user. */
export interface ProfileView {
  id: string;
  name: string;
  avatar: string;
  /** Their public playlists: the first ones, and how many there are. */
  playlists: readonly MediaCard[];
  playlistCount: number;
}

/** What the user has listened to the most lately. Only they can see it. */
export interface TopItems {
  artists: readonly MediaCard[];
  tracks: readonly Track[];
}
