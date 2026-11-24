import { Injectable, computed, signal } from '@angular/core';
import {
  IMPORT_ALBUM_TITLE_MAX_LENGTH,
  IMPORT_ARTIST_NAME_MAX_LENGTH,
  IMPORT_MAX_SONGS,
  IMPORT_TRACK_TITLE_MAX_LENGTH,
} from '@data/api/ingestion-api';
import {
  CreateImportBatchRequest,
  ImportAlbumOptionDto,
  ImportAlbumRequest,
  ImportAlbumTitleResolutionDto,
  ImportArtistNameResolutionDto,
  ImportArtistOptionDto,
  ImportArtistRequest,
  ImportPreviewDto,
} from '@data/api/ingestion.dtos';
import {
  AlbumCover,
  AlbumInUse,
  DraftAlbum,
  DraftAlbumChange,
  DraftArtist,
  DraftProblem,
  DraftSong,
  DraftSongChange,
  TagOption,
  cleanName,
  referenceKey,
} from '@data/models/ingestion.models';

/**
 * The import form's state between reading the links and saving.
 *
 * Artists and albums are entities of the draft: songs and albums point at them by id, each is
 * either an existing one on Stopify, a new one the import creates, or `unsure` (YouTube's name only
 * looked like something on Stopify). Lookups (`ArtistPicker`, `AlbumPicker`) add and pick them, so a
 * name is chosen once and used everywhere. Save stays blocked ({@link problems}) until nothing is
 * unsure and every new album is complete, mirroring `CreateImportBatchCommand`'s checks.
 *
 * Provided by the upload page, so each visit starts from scratch.
 */
@Injectable()
export class ImportDraft {
  private readonly _songs = signal<DraftSong[]>([]);
  private readonly _artists = signal(new Map<string, DraftArtist>());
  private readonly _albums = signal(new Map<string, DraftAlbum>());
  private readonly _genres = signal<TagOption[]>([]);
  private readonly _moods = signal<TagOption[]>([]);
  private nextId = 1;

  readonly songs = this._songs.asReadonly();
  /** Stopify's genres and moods, loaded by the page. */
  readonly genres = this._genres.asReadonly();
  readonly moods = this._moods.asReadonly();
  /** Set once Save was pressed with problems left: fields then show what's missing. */
  readonly showErrors = signal(false);
  readonly includedSongs = computed(() => this._songs().filter((song) => song.included));

  /** Albums that ticked songs are on, in the order their first song appears. */
  readonly albums = computed<AlbumInUse[]>(() => {
    const byId = new Map<string, AlbumInUse>();
    for (const song of this.includedSongs()) {
      const album = song.albumId ? this._albums().get(song.albumId) : undefined;
      if (!album) {
        continue;
      }
      let entry = byId.get(album.id);
      if (!entry) {
        entry = { album, songCount: 0, thumbnails: [] };
        byId.set(album.id, entry);
      }
      entry.songCount++;
      if (song.thumbnailUrl && !entry.thumbnails.includes(song.thumbnailUrl)) {
        entry.thumbnails.push(song.thumbnailUrl);
      }
    }
    return [...byId.values()];
  });

  /** Artists that ticked songs or new albums use, in the order they first appear. */
  readonly artists = computed<DraftArtist[]>(() => {
    const ids = new Set<string>();
    for (const song of this.includedSongs()) {
      song.mainArtistIds.forEach((id) => ids.add(id));
      song.featuredArtistIds.forEach((id) => ids.add(id));
    }
    for (const { album } of this.albums()) {
      if (album.state !== 'existing') {
        album.mainArtistIds.forEach((id) => ids.add(id));
      }
    }
    return [...ids].map((id) => this._artists().get(id)).filter((artist): artist is DraftArtist => !!artist);
  });

  /** Ids of artists used as a main artist (of a song or a new album): those must be the user's own. */
  private readonly mainArtistIds = computed(() => {
    const ids = new Set<string>();
    this.includedSongs().forEach((song) => song.mainArtistIds.forEach((id) => ids.add(id)));
    this.albums()
      .filter(({ album }) => album.state !== 'existing')
      .forEach(({ album }) => album.mainArtistIds.forEach((id) => ids.add(id)));
    return ids;
  });

  readonly newArtists = computed(() => this.artists().filter((artist) => artist.state === 'new'));
  readonly newAlbums = computed(() =>
    this.albums()
      .map(({ album }) => album)
      .filter((album) => album.state === 'new'),
  );

  /** Everything that keeps Save disabled; empty means the import can be saved. */
  readonly problems = computed<DraftProblem[]>(() => {
    const problems: DraftProblem[] = [];
    const songs = this.includedSongs();
    if (songs.length === 0) {
      problems.push({ target: 'draft', message: 'Tick at least one song to upload.' });
    }
    if (songs.length > IMPORT_MAX_SONGS) {
      problems.push({ target: 'draft', message: `An upload can contain at most ${IMPORT_MAX_SONGS} songs.` });
    }
    for (const song of songs) {
      problems.push(...songProblems(song));
    }
    const noGenre = songs.filter((song) => song.genreIds.length === 0).length;
    if (noGenre > 0) {
      problems.push({ target: 'genres', message: `${countSongs(noGenre)} ${noGenre === 1 ? 'needs' : 'need'} a genre.` });
    }
    const noMood = songs.filter((song) => song.moodIds.length === 0).length;
    if (noMood > 0) {
      problems.push({ target: 'moods', message: `${countSongs(noMood)} ${noMood === 1 ? 'needs' : 'need'} a mood.` });
    }
    const main = this.mainArtistIds();
    for (const artist of this.artists()) {
      problems.push(...artistProblems(artist, main.has(artist.id)));
    }
    const newTitles = new Set<string>();
    for (const { album } of this.albums()) {
      problems.push(...albumProblems(album));
      if (album.state === 'new') {
        const key = referenceKey(album.title);
        if (key && newTitles.has(key)) {
          problems.push({ target: `album:${album.id}`, message: `Two new albums are called "${album.title}".` });
        }
        newTitles.add(key);
      }
    }
    return problems;
  });

  readonly canSave = computed(() => this.problems().length === 0);

  artist(id: string): DraftArtist | undefined {
    return this._artists().get(id);
  }

  album(id: string | null): DraftAlbum | undefined {
    return id ? this._albums().get(id) : undefined;
  }

  setTagOptions(genres: readonly TagOption[], moods: readonly TagOption[]): void {
    const byName = (a: TagOption, b: TagOption) => a.name.localeCompare(b.name);
    this._genres.set([...genres].sort(byName));
    this._moods.set([...moods].sort(byName));
  }

  /** Starts the form from what the links contained, matching YouTube's names once. */
  load(preview: ImportPreviewDto): void {
    this.nextId = 1;
    this.showErrors.set(false);
    const artists = new Map<string, DraftArtist>();
    const albums = new Map<string, DraftAlbum>();
    const artistByName = new Map<string, string>();
    const albumByTitle = new Map<string, string>();
    const artistResolutions = new Map(
      (preview.resolutions?.artists ?? []).map((resolution) => [referenceKey(resolution.name), resolution]),
    );
    const albumResolutions = new Map(
      (preview.resolutions?.albums ?? []).map((resolution) => [referenceKey(resolution.title), resolution]),
    );

    const artistIdFor = (name: string): string => {
      const key = referenceKey(name);
      const known = artistByName.get(key);
      if (known) {
        return known;
      }
      const artist = artistFromResolution(this.newId('artist'), cleanName(name), artistResolutions.get(key));
      // Two YouTube spellings matched to the same Stopify artist become one.
      const same = artist.option && [...artists.values()].find((a) => a.option?.id === artist.option?.id);
      const id = same ? same.id : artist.id;
      if (!same) {
        artists.set(id, artist);
      }
      artistByName.set(key, id);
      return id;
    };

    const items = [...preview.items].sort((a, b) => a.order - b.order);
    const songs: DraftSong[] = items.map((item) => {
      const mainArtistIds = unique(item.mainArtists.filter((name) => cleanName(name)).map(artistIdFor));
      const featuredArtistIds = unique(item.featuredArtists.filter((name) => cleanName(name)).map(artistIdFor)).filter(
        (id) => !mainArtistIds.includes(id),
      );
      let albumId: string | null = null;
      const titleKey = referenceKey(item.albumTitle);
      if (titleKey) {
        albumId = albumByTitle.get(titleKey) ?? null;
        if (!albumId) {
          const album = albumFromResolution(this.newId('album'), cleanName(item.albumTitle), albumResolutions.get(titleKey));
          album.mainArtistIds = mainArtistIds.slice(0, 1);
          album.cover = item.thumbnailUrl ? { kind: 'thumbnail', url: item.thumbnailUrl } : null;
          albums.set(album.id, album);
          albumByTitle.set(titleKey, album.id);
          albumId = album.id;
        }
      }
      return {
        provider: item.provider,
        externalId: item.externalId,
        url: item.url,
        thumbnailUrl: item.thumbnailUrl,
        durationSeconds: item.durationSeconds,
        title: item.title,
        mainArtistIds,
        featuredArtistIds,
        albumId,
        genreIds: [],
        moodIds: [],
        isExplicit: false,
        included: item.previousImport === null,
        previousImport: item.previousImport,
      };
    });

    this._artists.set(artists);
    this._albums.set(albums);
    this._songs.set(songs);
  }

  updateSong(externalId: string, change: DraftSongChange): void {
    this.updateSongs([externalId], change);
  }

  /** One change for several songs (the bulk edit). */
  updateSongs(externalIds: readonly string[], change: DraftSongChange): void {
    const ids = new Set(externalIds);
    this._songs.update((songs) =>
      songs.map((song) => {
        if (!ids.has(song.externalId)) {
          return song;
        }
        const next = { ...song, ...change };
        // An artist is either main or featured on a song, not both.
        next.featuredArtistIds = next.featuredArtistIds.filter((id) => !next.mainArtistIds.includes(id));
        return next;
      }),
    );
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

  /** An existing Stopify artist for a lookup; the same artist picked twice is one draft artist. */
  useExistingArtist(option: ImportArtistOptionDto): string {
    const same = [...this._artists().values()].find((artist) => artist.option?.id === option.id);
    if (same) {
      return same.id;
    }
    return this.putArtist({ id: this.newId('artist'), name: option.name, state: 'existing', option, candidates: [] });
  }

  /** A new artist for a lookup; creating the same name twice gives the same new artist. */
  createArtist(name: string): string {
    const key = referenceKey(name);
    const same = [...this._artists().values()].find(
      (artist) => artist.state === 'new' && referenceKey(artist.name) === key,
    );
    if (same) {
      return same.id;
    }
    return this.putArtist({ id: this.newId('artist'), name: cleanName(name), state: 'new', option: null, candidates: [] });
  }

  /** Settles an unsure artist (or changes a chosen one): a Stopify artist, or a new one under its name. */
  resolveArtist(id: string, choice: ImportArtistOptionDto | 'new'): void {
    const artist = this._artists().get(id);
    if (!artist) {
      return;
    }
    if (choice === 'new') {
      const target = this.createArtist(artist.name);
      if (target !== id) {
        this.replaceArtist(id, target);
      }
      return;
    }
    const same = [...this._artists().values()].find((a) => a.id !== id && a.option?.id === choice.id);
    if (same) {
      this.replaceArtist(id, same.id);
      return;
    }
    this.putArtist({ ...artist, name: choice.name, state: 'existing', option: choice });
  }

  /** An existing Stopify album for a lookup; the same album picked twice is one draft album. */
  useExistingAlbum(option: ImportAlbumOptionDto): string {
    const same = [...this._albums().values()].find((album) => album.option?.id === option.id);
    if (same) {
      return same.id;
    }
    return this.putAlbum({
      id: this.newId('album'),
      title: option.title,
      state: 'existing',
      option,
      candidates: [],
      mainArtistIds: [],
      cover: null,
    });
  }

  /**
   * A new album for a lookup. Its main artists and cover start as the given song's,
   * so creating it from a song's Album field needs no more typing in the common case.
   */
  createAlbum(title: string, seed?: DraftSong): string {
    return this.putAlbum({
      id: this.newId('album'),
      title: cleanName(title),
      state: 'new',
      option: null,
      candidates: [],
      mainArtistIds: seed?.mainArtistIds.slice(0, 1) ?? [],
      cover: seed?.thumbnailUrl ? { kind: 'thumbnail', url: seed.thumbnailUrl } : null,
    });
  }

  /** Settles an unsure album, or turns an album into an existing or a new one. */
  resolveAlbum(id: string, choice: ImportAlbumOptionDto | 'new'): void {
    const album = this._albums().get(id);
    if (!album) {
      return;
    }
    if (choice === 'new') {
      const seed = this.includedSongs().find((song) => song.albumId === id);
      this.putAlbum({
        ...album,
        state: 'new',
        option: null,
        mainArtistIds: album.mainArtistIds.length > 0 ? album.mainArtistIds : (seed?.mainArtistIds.slice(0, 1) ?? []),
        cover: album.cover ?? (seed?.thumbnailUrl ? { kind: 'thumbnail', url: seed.thumbnailUrl } : null),
      });
      return;
    }
    const same = [...this._albums().values()].find((a) => a.id !== id && a.option?.id === choice.id);
    if (same) {
      this.moveSongsToAlbum(id, same.id);
      return;
    }
    this.putAlbum({ ...album, title: choice.title, state: 'existing', option: choice });
  }

  updateAlbum(id: string, change: DraftAlbumChange): void {
    const album = this._albums().get(id);
    if (album) {
      this.putAlbum({ ...album, ...change });
    }
  }

  /** Puts every song of one album onto another (e.g. "use an existing album instead"). */
  moveSongsToAlbum(fromId: string, toId: string): void {
    this._songs.update((songs) => songs.map((song) => (song.albumId === fromId ? { ...song, albumId: toId } : song)));
  }

  /** The body of `POST /imports`; only valid once {@link canSave}. */
  toRequest(): CreateImportBatchRequest {
    const artistKeys = new Map(this.artists().map((artist, index) => [artist.id, `artist-${index + 1}`]));
    const albumKeys = new Map(this.albums().map(({ album }, index) => [album.id, `album-${index + 1}`]));
    const keysOf = (ids: readonly string[]) =>
      unique(ids.map((id) => artistKeys.get(id)).filter((key): key is string => !!key));

    const artists: ImportArtistRequest[] = this.artists().map((artist) => {
      const key = artistKeys.get(artist.id) ?? '';
      return artist.state === 'existing' && artist.option
        ? { key, existingArtistId: artist.option.id, name: artist.option.name }
        : { key, name: artist.name };
    });

    const albums: ImportAlbumRequest[] = this.albums().map(({ album }) => {
      const key = albumKeys.get(album.id) ?? '';
      if (album.state === 'existing' && album.option) {
        return { key, existingAlbumId: album.option.id, title: album.option.title };
      }
      const request: ImportAlbumRequest = { key, title: album.title, newMainArtistKeys: keysOf(album.mainArtistIds) };
      setCover(request, album.cover);
      return request;
    });

    const items = this.includedSongs().map((song) => {
      const mainArtistKeys = keysOf(song.mainArtistIds);
      return {
        provider: song.provider,
        externalId: song.externalId,
        title: song.title.trim(),
        mainArtistKeys,
        featuredArtistKeys: keysOf(song.featuredArtistIds).filter((key) => !mainArtistKeys.includes(key)),
        albumKey: (song.albumId && albumKeys.get(song.albumId)) || '',
        isExplicit: song.isExplicit,
        genreIds: [...song.genreIds],
        moodIds: [...song.moodIds],
      };
    });

    return { artists, albums, items };
  }

  private replaceArtist(fromId: string, toId: string): void {
    const swap = (ids: readonly string[]) => unique(ids.map((id) => (id === fromId ? toId : id)));
    this._songs.update((songs) =>
      songs.map((song) => {
        const mainArtistIds = swap(song.mainArtistIds);
        return {
          ...song,
          mainArtistIds,
          featuredArtistIds: swap(song.featuredArtistIds).filter((id) => !mainArtistIds.includes(id)),
        };
      }),
    );
    this._albums.update(
      (albums) => new Map([...albums].map(([id, album]) => [id, { ...album, mainArtistIds: swap(album.mainArtistIds) }])),
    );
  }

  private putArtist(artist: DraftArtist): string {
    this._artists.update((artists) => new Map(artists).set(artist.id, artist));
    return artist.id;
  }

  private putAlbum(album: DraftAlbum): string {
    this._albums.update((albums) => new Map(albums).set(album.id, album));
    return album.id;
  }

  private newId(prefix: string): string {
    return `${prefix}-${this.nextId++}`;
  }
}

function artistFromResolution(id: string, name: string, resolution?: ImportArtistNameResolutionDto): DraftArtist {
  const candidates = resolution?.candidates ?? [];
  if (resolution?.match === 'matched' && candidates.length === 1) {
    return { id, name: candidates[0].name, state: 'existing', option: candidates[0], candidates: [] };
  }
  if (candidates.length > 0) {
    return { id, name, state: 'unsure', option: null, candidates };
  }
  return { id, name, state: 'new', option: null, candidates: [] };
}

function albumFromResolution(id: string, title: string, resolution?: ImportAlbumTitleResolutionDto): DraftAlbum {
  const candidates = resolution?.candidates ?? [];
  const usable = candidates.filter((candidate) => candidate.canUse);
  const base: DraftAlbum = { id, title, state: 'new', option: null, candidates: [], mainArtistIds: [], cover: null };
  if (resolution?.match === 'matched' && candidates.length === 1 && usable.length === 1) {
    return { ...base, title: usable[0].title, state: 'existing', option: usable[0] };
  }
  if (usable.length > 0) {
    return { ...base, state: 'unsure', candidates };
  }
  return base;
}

function songProblems(song: DraftSong): DraftProblem[] {
  const target = `song:${song.externalId}`;
  const name = song.title.trim() || 'A song';
  const problems: DraftProblem[] = [];
  if (!song.title.trim()) {
    problems.push({ target, message: 'Every song needs a title.' });
  } else if (song.title.trim().length > IMPORT_TRACK_TITLE_MAX_LENGTH) {
    problems.push({ target, message: `"${name}" is longer than ${IMPORT_TRACK_TITLE_MAX_LENGTH} characters.` });
  }
  if (song.mainArtistIds.length === 0) {
    problems.push({ target, message: `"${name}" needs a main artist.` });
  }
  if (!song.albumId) {
    problems.push({ target, message: `"${name}" needs an album.` });
  }
  return problems;
}

function artistProblems(artist: DraftArtist, usedAsMain: boolean): DraftProblem[] {
  const target = `artist:${artist.id}`;
  if (artist.state === 'unsure') {
    return [{ target, message: `Choose who "${artist.name}" is: an artist on Stopify or a new one.` }];
  }
  if (artist.state === 'new' && artist.name.length > IMPORT_ARTIST_NAME_MAX_LENGTH) {
    return [{ target, message: `"${artist.name}" is longer than ${IMPORT_ARTIST_NAME_MAX_LENGTH} characters.` }];
  }
  if (artist.state === 'existing' && usedAsMain && artist.option && !artist.option.canUseAsMainArtist) {
    return [{ target, message: `${artist.name} isn't your artist, so it can only be featured.` }];
  }
  return [];
}

function albumProblems(album: DraftAlbum): DraftProblem[] {
  const target = `album:${album.id}`;
  if (album.state === 'unsure') {
    return [{ target, message: `Choose whether "${album.title}" is an album on Stopify or a new one.` }];
  }
  if (album.state === 'existing') {
    return album.option?.canUse === false ? [{ target, message: `You can't add songs to ${album.title}.` }] : [];
  }
  const problems: DraftProblem[] = [];
  if (!album.title.trim()) {
    problems.push({ target, message: 'Every new album needs a title.' });
  } else if (album.title.length > IMPORT_ALBUM_TITLE_MAX_LENGTH) {
    problems.push({
      target,
      message: `"${album.title}" is longer than ${IMPORT_ALBUM_TITLE_MAX_LENGTH} characters, the limit for album titles.`,
    });
  }
  if (album.mainArtistIds.length === 0) {
    problems.push({ target, message: `"${album.title || 'A new album'}" needs a main artist.` });
  }
  if (!album.cover) {
    problems.push({ target, message: `"${album.title || 'A new album'}" needs a cover.` });
  }
  return problems;
}

function setCover(request: ImportAlbumRequest, cover: AlbumCover | null): void {
  if (cover?.kind === 'upload') {
    request.coverImageId = cover.imageId;
  } else if (cover?.kind === 'thumbnail') {
    request.coverSourceUrl = cover.url;
  }
}

function countSongs(count: number): string {
  return count === 1 ? '1 song' : `${count} songs`;
}

function unique<T>(values: readonly T[]): T[] {
  return [...new Set(values)];
}
