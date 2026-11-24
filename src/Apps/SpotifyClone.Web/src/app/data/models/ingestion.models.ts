import { ImportAlbumOptionDto, ImportArtistOptionDto, PreviousImportDto } from '@data/api/ingestion.dtos';

/**
 * How sure the form is about an artist or album:
 * - `existing`: one on Stopify (✓ chip),
 * - `new`: will be created by the import (+ chip),
 * - `unsure`: YouTube's name looked like something on Stopify; the user has to pick (yellow chip).
 */
export type DraftState = 'existing' | 'new' | 'unsure';

/** An artist the import refers to. Songs and albums point at it by {@link id}, so it is chosen once. */
export interface DraftArtist {
  /** Local to the form, never sent as a Stopify id. */
  id: string;
  /** The Stopify name when existing, otherwise the name to create (or YouTube's, while unsure). */
  name: string;
  state: DraftState;
  option: ImportArtistOptionDto | null;
  /** What Stopify had that looked similar, for an unsure artist. */
  candidates: ImportArtistOptionDto[];
}

export type AlbumCover = { kind: 'thumbnail'; url: string } | { kind: 'upload'; imageId: string };

/** An album the import puts songs on. */
export interface DraftAlbum {
  id: string;
  /** The Stopify title when existing, otherwise the title to create. */
  title: string;
  state: DraftState;
  option: ImportAlbumOptionDto | null;
  candidates: ImportAlbumOptionDto[];
  /** Main artists of a new album (draft artist ids). */
  mainArtistIds: string[];
  cover: AlbumCover | null;
}

/** One song of the form, editable until the import is saved. */
export interface DraftSong {
  provider: string;
  /** The YouTube video id; unique within a draft. */
  externalId: string;
  url: string;
  thumbnailUrl: string | null;
  durationSeconds: number | null;
  title: string;
  mainArtistIds: string[];
  featuredArtistIds: string[];
  albumId: string | null;
  /** Catalog genre and mood ids: every track needs at least one of each. */
  genreIds: string[];
  moodIds: string[];
  isExplicit: boolean;
  /** Unticked songs are left out of the import. Songs imported before start unticked. */
  included: boolean;
  previousImport: PreviousImportDto | null;
}

export type DraftSongChange = Partial<
  Pick<
    DraftSong,
    'title' | 'mainArtistIds' | 'featuredArtistIds' | 'albumId' | 'genreIds' | 'moodIds' | 'isExplicit' | 'included'
  >
>;

export type DraftAlbumChange = Partial<Pick<DraftAlbum, 'title' | 'mainArtistIds' | 'cover'>>;

/** An album as the albums panel shows it: only albums that ticked songs are on. */
export interface AlbumInUse {
  album: DraftAlbum;
  songCount: number;
  /** Thumbnails of its songs, offered as the new album's cover. */
  thumbnails: string[];
}

/** A genre or mood to choose from (Stopify's own lists; nothing new is created by an upload). */
export interface TagOption {
  id: string;
  name: string;
}

/** Why Save is disabled, in words the form shows next to the button. */
export interface DraftProblem {
  /** `artist:<id>`, `album:<id>`, `song:<externalId>`, `genres`, `moods` or `draft`. */
  target: string;
  message: string;
}

/** Lower-case, trimmed, single spaces: how the form decides two names are the same. */
export function referenceKey(name: string): string {
  return name.trim().replace(/\s+/g, ' ').toLowerCase();
}

/** Trimmed with single spaces: how typed names are kept. */
export function cleanName(name: string): string {
  return name.trim().replace(/\s+/g, ' ');
}
