import {
  ImportAlbumOptionDto,
  ImportArtistOptionDto,
  ImportNameMatch,
  PreviousImportDto,
} from '@data/api/ingestion.dtos';

/** One song of the import form, editable until the import is saved. */
export interface DraftSong {
  provider: string;
  /** The YouTube video id; unique within a draft. */
  externalId: string;
  url: string;
  thumbnailUrl: string | null;
  durationSeconds: number | null;
  title: string;
  mainArtists: string[];
  featuredArtists: string[];
  albumTitle: string;
  isExplicit: boolean;
  /** Unticked songs are left out of the import. Songs imported before start unticked. */
  included: boolean;
  previousImport: PreviousImportDto | null;
}

export type DraftSongChange = Partial<
  Pick<DraftSong, 'title' | 'mainArtists' | 'featuredArtists' | 'albumTitle' | 'isExplicit' | 'included'>
>;

export type ArtistChoice = { kind: 'existing'; option: ImportArtistOptionDto } | { kind: 'new' };

export type AlbumCover = { kind: 'thumbnail'; url: string } | { kind: 'upload'; imageId: string };

export interface NewAlbumDetails {
  /** Artist names; each becomes an artist reference of its own that needs resolving too. */
  mainArtists: string[];
  cover: AlbumCover | null;
}

export type AlbumChoice = { kind: 'existing'; option: ImportAlbumOptionDto } | ({ kind: 'new' } & NewAlbumDetails);

/** `checking` while the API is matching a name nobody looked up yet. */
export type ReferenceMatch = ImportNameMatch | 'checking';

/** An artist name used somewhere in the draft, with what it was matched to and what the user picked. */
export interface ArtistReference {
  /** The normalised name; the same artist typed twice is one reference. */
  key: string;
  name: string;
  match: ReferenceMatch;
  candidates: ImportArtistOptionDto[];
  choice: ArtistChoice | null;
  /** Used as a main artist of a song or of a new album (an own artist is needed then). */
  usedAsMain: boolean;
  songCount: number;
}

/** An album title used by the draft's songs. */
export interface AlbumReference {
  key: string;
  title: string;
  match: ReferenceMatch;
  candidates: ImportAlbumOptionDto[];
  choice: AlbumChoice | null;
  songCount: number;
  /** Thumbnails of its songs, offered as the new album's cover. */
  thumbnails: string[];
}

/** Why Save is disabled, in words the form shows next to the button. */
export interface DraftProblem {
  /** `artist:<key>`, `album:<key>`, `song:<externalId>` or `draft`. */
  target: string;
  message: string;
}

/** Lower-case, trimmed, single spaces: how the form decides two names are the same. */
export function referenceKey(name: string): string {
  return name.trim().replace(/\s+/g, ' ').toLowerCase();
}

/** "A, B ,C" → ["A", "B", "C"]: how the song table edits artist lists. */
export function splitNames(text: string): string[] {
  return text
    .split(',')
    .map((name) => name.trim().replace(/\s+/g, ' '))
    .filter((name) => name.length > 0);
}
