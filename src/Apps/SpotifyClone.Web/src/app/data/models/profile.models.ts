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
  /** Their public playlists: the first ones, and how many there are. */
  playlists: readonly MediaCard[];
  playlistCount: number;
}

/** What the user has listened to the most lately. Only they can see it. */
export interface TopItems {
  artists: readonly MediaCard[];
  tracks: readonly Track[];
}
