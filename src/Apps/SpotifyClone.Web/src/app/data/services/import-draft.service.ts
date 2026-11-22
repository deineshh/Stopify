import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, of, tap } from 'rxjs';
import {
  IMPORT_ALBUM_TITLE_MAX_LENGTH,
  IMPORT_ARTIST_NAME_MAX_LENGTH,
  IMPORT_MAX_SONGS,
  IMPORT_TRACK_TITLE_MAX_LENGTH,
  IngestionApi,
} from '@data/api/ingestion-api';
import {
  CreateImportBatchRequest,
  ImportAlbumOptionDto,
  ImportAlbumRequest,
  ImportArtistOptionDto,
  ImportArtistRequest,
  ImportNameMatch,
  ImportPreviewDto,
  ImportReferenceResolutionsDto,
} from '@data/api/ingestion.dtos';
import {
  AlbumChoice,
  AlbumReference,
  ArtistChoice,
  ArtistReference,
  DraftProblem,
  DraftSong,
  DraftSongChange,
  NewAlbumDetails,
  referenceKey,
} from '@data/models/ingestion.models';

interface Match<T> {
  match: ImportNameMatch;
  candidates: T[];
}

/**
 * The import form's state between reading the links and saving: the songs, every artist name and
 * album title they use, and what each of those was matched to or chosen as.
 *
 * Save stays blocked ({@link problems}) until every artist and album is either an existing one or
 * a new one, mirroring the checks `CreateImportBatchCommand` runs on the API.
 * Provided by the upload page, so each visit starts from scratch.
 */
@Injectable()
export class ImportDraft {
  private readonly api = inject(IngestionApi);

  private readonly _songs = signal<DraftSong[]>([]);
  private readonly artistMatches = signal(new Map<string, Match<ImportArtistOptionDto>>());
  private readonly albumMatches = signal(new Map<string, Match<ImportAlbumOptionDto>>());
  private readonly artistChoices = signal(new Map<string, ArtistChoice>());
  private readonly albumChoices = signal(new Map<string, AlbumChoice>());
  /** Names sent to the API and not answered yet. */
  private readonly checking = signal(new Set<string>());

  readonly songs = this._songs.asReadonly();
  readonly includedSongs = computed(() => this._songs().filter((song) => song.included));

  readonly albums = computed<AlbumReference[]>(() => {
    const byKey = new Map<string, AlbumReference>();
    for (const song of this.includedSongs()) {
      const key = referenceKey(song.albumTitle);
      if (!key) {
        continue;
      }
      let album = byKey.get(key);
      if (!album) {
        const found = this.albumMatches().get(key);
        album = {
          key,
          title: song.albumTitle.trim(),
          match: found?.match ?? (this.checking().has(`album:${key}`) ? 'checking' : 'missing'),
          candidates: found?.candidates ?? [],
          choice: this.albumChoices().get(key) ?? null,
          songCount: 0,
          thumbnails: [],
        };
        byKey.set(key, album);
      }
      album.songCount++;
      if (song.thumbnailUrl && !album.thumbnails.includes(song.thumbnailUrl)) {
        album.thumbnails.push(song.thumbnailUrl);
      }
    }
    return [...byKey.values()];
  });

  readonly artists = computed<ArtistReference[]>(() => {
    const byKey = new Map<string, ArtistReference>();
    const add = (name: string, asMain: boolean, countSong: boolean) => {
      const key = referenceKey(name);
      if (!key) {
        return;
      }
      let artist = byKey.get(key);
      if (!artist) {
        const found = this.artistMatches().get(key);
        artist = {
          key,
          name: name.trim(),
          match: found?.match ?? (this.checking().has(`artist:${key}`) ? 'checking' : 'missing'),
          candidates: found?.candidates ?? [],
          choice: this.artistChoices().get(key) ?? null,
          usedAsMain: false,
          songCount: 0,
        };
        byKey.set(key, artist);
      }
      artist.usedAsMain ||= asMain;
      if (countSong) {
        artist.songCount++;
      }
    };
    for (const song of this.includedSongs()) {
      const main = new Set(song.mainArtists.map(referenceKey));
      song.mainArtists.forEach((name) => add(name, true, true));
      song.featuredArtists.filter((name) => !main.has(referenceKey(name))).forEach((name) => add(name, false, true));
    }
    for (const album of this.albums()) {
      if (album.choice?.kind === 'new') {
        album.choice.mainArtists.forEach((name) => add(name, true, false));
      }
    }
    return [...byKey.values()];
  });

  /** Everything that keeps Save disabled; empty means the import can be saved. */
  readonly problems = computed<DraftProblem[]>(() => {
    const problems: DraftProblem[] = [];
    const songs = this.includedSongs();
    if (songs.length === 0) {
      problems.push({ target: 'draft', message: 'Tick at least one song to import.' });
    }
    if (songs.length > IMPORT_MAX_SONGS) {
      problems.push({ target: 'draft', message: `An import can contain at most ${IMPORT_MAX_SONGS} songs.` });
    }
    for (const song of songs) {
      const target = `song:${song.externalId}`;
      if (!song.title.trim()) {
        problems.push({ target, message: 'Every song needs a title.' });
      } else if (song.title.trim().length > IMPORT_TRACK_TITLE_MAX_LENGTH) {
        problems.push({ target, message: `"${song.title}" is longer than ${IMPORT_TRACK_TITLE_MAX_LENGTH} characters.` });
      }
      if (song.mainArtists.length === 0) {
        problems.push({ target, message: `"${song.title || 'A song'}" needs a main artist.` });
      }
      if (!song.albumTitle.trim()) {
        problems.push({ target, message: `"${song.title || 'A song'}" needs an album.` });
      }
    }
    for (const artist of this.artists()) {
      problems.push(...artistProblems(artist));
    }
    for (const album of this.albums()) {
      problems.push(...albumProblems(album));
    }
    return problems;
  });

  /** Names still being matched block Save too, but aren't the user's problem to fix. */
  readonly isChecking = computed(() => this.checking().size > 0);
  readonly canSave = computed(() => this.problems().length === 0 && !this.isChecking());

  /** Starts the form from what the links contained. Songs imported before start unticked. */
  load(preview: ImportPreviewDto): void {
    this._songs.set(
      [...preview.items]
        .sort((a, b) => a.order - b.order)
        .map((item) => ({
          provider: item.provider,
          externalId: item.externalId,
          url: item.url,
          thumbnailUrl: item.thumbnailUrl,
          durationSeconds: item.durationSeconds,
          title: item.title,
          mainArtists: [...item.mainArtists],
          featuredArtists: [...item.featuredArtists],
          albumTitle: item.albumTitle,
          isExplicit: false,
          included: item.previousImport === null,
          previousImport: item.previousImport,
        })),
    );
    this.artistMatches.set(new Map());
    this.albumMatches.set(new Map());
    this.artistChoices.set(new Map());
    this.albumChoices.set(new Map());
    if (preview.resolutions) {
      this.applyResolutions(preview.resolutions);
    }
  }

  updateSong(externalId: string, change: DraftSongChange): void {
    this.updateSongs([externalId], change);
  }

  /** The bulk edit: one change for several songs. */
  updateSongs(externalIds: readonly string[], change: DraftSongChange): void {
    const ids = new Set(externalIds);
    this._songs.update((songs) => songs.map((song) => (ids.has(song.externalId) ? { ...song, ...change } : song)));
  }

  /** Moves a song up (-1) or down (+1); the order is the order on its album. */
  moveSong(externalId: string, delta: -1 | 1): void {
    this._songs.update((songs) => {
      const from = songs.findIndex((song) => song.externalId === externalId);
      const to = from + delta;
      if (from < 0 || to < 0 || to >= songs.length) {
        return songs;
      }
      const next = [...songs];
      [next[from], next[to]] = [next[to], next[from]];
      return next;
    });
  }

  chooseArtist(key: string, choice: ArtistChoice | null): void {
    this.artistChoices.update((choices) => withEntry(choices, key, choice));
  }

  chooseAlbum(key: string, choice: AlbumChoice | null): void {
    this.albumChoices.update((choices) => withEntry(choices, key, choice));
  }

  /** "Create new" for an album: its main artist and cover start as its first song's. */
  createAlbum(key: string): void {
    const songs = this.includedSongs().filter((song) => referenceKey(song.albumTitle) === key);
    const thumbnail = songs.find((song) => song.thumbnailUrl)?.thumbnailUrl;
    this.chooseAlbum(key, {
      kind: 'new',
      mainArtists: songs[0]?.mainArtists.slice(0, 1) ?? [],
      cover: thumbnail ? { kind: 'thumbnail', url: thumbnail } : null,
    });
  }

  updateNewAlbum(key: string, change: Partial<NewAlbumDetails>): void {
    const current = this.albumChoices().get(key);
    if (current?.kind === 'new') {
      this.chooseAlbum(key, { ...current, ...change });
    }
  }

  /**
   * Matches the names nobody looked up yet (typed in the song table, or a new album's artist)
   * against the catalog. Matched names with one clear candidate are picked straight away.
   */
  checkNewNames(): Observable<void> {
    const artistNames = this.artists()
      .filter((artist) => !this.artistMatches().has(artist.key) && !this.checking().has(`artist:${artist.key}`))
      .map((artist) => artist.name);
    const albumTitles = this.albums()
      .filter((album) => !this.albumMatches().has(album.key) && !this.checking().has(`album:${album.key}`))
      .map((album) => album.title);
    if (artistNames.length === 0 && albumTitles.length === 0) {
      return of(undefined);
    }
    const keys = [
      ...artistNames.map((name) => `artist:${referenceKey(name)}`),
      ...albumTitles.map((title) => `album:${referenceKey(title)}`),
    ];
    this.checking.update((set) => new Set([...set, ...keys]));
    const done = () => this.checking.update((set) => new Set([...set].filter((key) => !keys.includes(key))));
    return this.api.resolve(artistNames, albumTitles).pipe(
      tap({ next: (resolutions) => this.applyResolutions(resolutions), finalize: done }),
      map(() => undefined),
    );
  }

  /** The body of `POST /imports`; only valid once {@link canSave}. */
  toRequest(): CreateImportBatchRequest {
    const artistKeys = new Map(this.artists().map((artist, index) => [artist.key, `artist-${index + 1}`]));
    const albumKeys = new Map(this.albums().map((album, index) => [album.key, `album-${index + 1}`]));
    const keysOf = (names: readonly string[]) => [
      ...new Set(names.map((name) => artistKeys.get(referenceKey(name))).filter((key): key is string => !!key)),
    ];

    const artists: ImportArtistRequest[] = this.artists().map((artist) => {
      const key = artistKeys.get(artist.key) ?? '';
      return artist.choice?.kind === 'existing'
        ? { key, existingArtistId: artist.choice.option.id, name: artist.choice.option.name }
        : { key, name: artist.name };
    });

    const albums: ImportAlbumRequest[] = this.albums().map((album) => {
      const key = albumKeys.get(album.key) ?? '';
      const choice = album.choice;
      if (choice?.kind === 'existing') {
        return { key, existingAlbumId: choice.option.id, title: choice.option.title };
      }
      const request: ImportAlbumRequest = { key, title: album.title, newMainArtistKeys: keysOf(choice?.mainArtists ?? []) };
      if (choice?.cover?.kind === 'upload') {
        request.coverImageId = choice.cover.imageId;
      } else if (choice?.cover?.kind === 'thumbnail') {
        request.coverSourceUrl = choice.cover.url;
      }
      return request;
    });

    const items = this.includedSongs().map((song) => {
      const mainArtistKeys = keysOf(song.mainArtists);
      return {
        provider: song.provider,
        externalId: song.externalId,
        title: song.title.trim(),
        mainArtistKeys,
        featuredArtistKeys: keysOf(song.featuredArtists).filter((key) => !mainArtistKeys.includes(key)),
        albumKey: albumKeys.get(referenceKey(song.albumTitle)) ?? '',
        isExplicit: song.isExplicit,
        genreIds: [],
        moodIds: [],
      };
    });

    return { artists, albums, items };
  }

  private applyResolutions(resolutions: ImportReferenceResolutionsDto): void {
    const artistMatches = new Map(this.artistMatches());
    const artistChoices = new Map(this.artistChoices());
    for (const artist of resolutions.artists) {
      const key = referenceKey(artist.name);
      artistMatches.set(key, { match: artist.match, candidates: artist.candidates });
      const [only] = artist.candidates;
      if (artist.match === 'matched' && artist.candidates.length === 1 && !artistChoices.has(key)) {
        artistChoices.set(key, { kind: 'existing', option: only });
      }
    }
    const albumMatches = new Map(this.albumMatches());
    const albumChoices = new Map(this.albumChoices());
    for (const album of resolutions.albums) {
      const key = referenceKey(album.title);
      albumMatches.set(key, { match: album.match, candidates: album.candidates });
      const [only] = album.candidates;
      if (album.match === 'matched' && album.candidates.length === 1 && only.canUse && !albumChoices.has(key)) {
        albumChoices.set(key, { kind: 'existing', option: only });
      }
    }
    this.artistMatches.set(artistMatches);
    this.artistChoices.set(artistChoices);
    this.albumMatches.set(albumMatches);
    this.albumChoices.set(albumChoices);
  }
}

function artistProblems(artist: ArtistReference): DraftProblem[] {
  const target = `artist:${artist.key}`;
  if (artist.match === 'checking') {
    return [];
  }
  if (!artist.choice) {
    return [{ target, message: `Choose an existing artist or create "${artist.name}".` }];
  }
  if (artist.choice.kind === 'new' && artist.name.length > IMPORT_ARTIST_NAME_MAX_LENGTH) {
    return [{ target, message: `Artist names can be at most ${IMPORT_ARTIST_NAME_MAX_LENGTH} characters long.` }];
  }
  if (artist.choice.kind === 'existing' && artist.usedAsMain && !artist.choice.option.canUseAsMainArtist) {
    return [{ target, message: `${artist.choice.option.name} isn't your artist, so it can only be featured.` }];
  }
  return [];
}

function albumProblems(album: AlbumReference): DraftProblem[] {
  const target = `album:${album.key}`;
  const choice = album.choice;
  if (album.match === 'checking') {
    return [];
  }
  if (!choice) {
    return [{ target, message: `Choose an existing album or create "${album.title}".` }];
  }
  if (choice.kind === 'existing') {
    return choice.option.canUse ? [] : [{ target, message: `You can't add songs to ${choice.option.title}.` }];
  }
  const problems: DraftProblem[] = [];
  if (album.title.length > IMPORT_ALBUM_TITLE_MAX_LENGTH) {
    problems.push({
      target,
      message: `Album titles can be at most ${IMPORT_ALBUM_TITLE_MAX_LENGTH} characters long. Rename "${album.title}" in the songs.`,
    });
  }
  if (choice.mainArtists.length === 0) {
    problems.push({ target, message: `"${album.title}" needs a main artist.` });
  }
  if (!choice.cover) {
    problems.push({ target, message: `"${album.title}" needs a cover.` });
  }
  return problems;
}

function withEntry<T>(map: ReadonlyMap<string, T>, key: string, value: T | null): Map<string, T> {
  const next = new Map(map);
  if (value === null) {
    next.delete(key);
  } else {
    next.set(key, value);
  }
  return next;
}
