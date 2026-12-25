import type { PlaybackTarget } from './player.models';

/**
 * View models for the catalog UI. They describe what the screens render,
 * so the API layer can map backend DTOs onto them later without touching components.
 */

export interface EntityRef {
  id: string;
  name: string;
}

export type CoverShape = 'rounded' | 'circle';

export type MediaKind = 'album' | 'single' | 'ep' | 'playlist' | 'artist' | 'profile' | 'mix';

/** A card in a horizontal shelf (album, playlist, artist, mix, ...). */
export interface MediaCard {
  id: string;
  kind: MediaKind;
  /** Mixes ("Made For") have no title, only a description: their name is on the cover. */
  title?: string;
  cover: string;
  coverLabel?: CoverLabel;
  shape: CoverShape;
  /** Values followed by a bullet, e.g. the release year. */
  meta?: readonly string[];
  /** Plain description segments, e.g. "Artist" or "2 Followers". */
  text?: readonly string[];
  /** Linked artists, rendered as a comma separated list. */
  authors?: readonly EntityRef[];
}

/** A name shown on a cover. */
export interface CoverLabel {
  text: string;
  /** Behind the text, dark enough for white letters. */
  color: string;
}

/** A titled, single-row group of cards ("Jump back in", "Fans also like", ...). */
export interface MediaShelf {
  id: string;
  eyebrow?: string;
  title: string;
  /** A page with more of it ("See discography"). Without one, "Show all" opens up the row. */
  more?: { label: string; link: readonly string[] };
  filters?: readonly ShelfFilter[];
  items: readonly MediaCard[];
}

/** A chip above a shelf that narrows it down. */
export interface ShelfFilter {
  label: string;
  /** What it leaves; everything if not set. */
  kinds?: readonly MediaKind[];
}

export interface Track {
  id: string;
  title: string;
  artists: readonly EntityRef[];
  album: EntityRef;
  cover: string;
  durationSeconds: number;
  /** ISO date the track was added to the playlist. */
  addedAt?: string;
  saved?: boolean;
  explicit?: boolean;
  /** Who is credited and how (only known for tracks loaded on their own, not album listings). */
  credits?: readonly TrackCredit[];
  /** Who manages each of its main artists (`null`: nobody), so who may edit it. Not known in search results. */
  ownerIds?: readonly (string | null)[];
}

export interface TrackCredit {
  artist: EntityRef;
  role: 'Main Artist' | 'Featured Artist';
}

/** The API keeps them apart, but they are browsed and played the same way. */
export type GenreKind = 'genre' | 'mood';

export interface Genre {
  kind: GenreKind;
  id: string;
  name: string;
  image: string;
  /** Background colour of the browse tile. */
  color: string;
}

export interface ShortcutItem {
  id: string;
  title: string;
  cover: string;
  link: readonly string[];
  /** What its play button starts. */
  target: PlaybackTarget;
}
