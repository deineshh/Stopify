import { MediaCard, Track } from './catalog.models';

/** From the lowest to the highest: each may do what the ones before it may. */
export const USER_ROLES = ['listener', 'creator', 'admin'] as const;
export type UserRole = (typeof USER_ROLES)[number];

/** What everyone can see of a user. */
export interface ProfileView {
  id: string;
  name: string;
  role: UserRole;
  avatar: string;
  /** Of each the first ones, and how many there are. Only public playlists. */
  playlists: readonly MediaCard[];
  playlistCount: number;
  followers: readonly MediaCard[];
  followerCount: number;
  following: readonly MediaCard[];
  followingCount: number;
}

/** Somebody the user follows, and what they listen to right now or played last. */
export interface FriendActivity {
  /** The user's id. */
  id: string;
  name: string;
  avatar: string;
  track: Track;
  /** In milliseconds since 1970. */
  playedAt: number;
  playing: boolean;
}

/** What the user has listened to the most lately. Only they can see it. */
export interface TopItems {
  artists: readonly MediaCard[];
  tracks: readonly Track[];
}
