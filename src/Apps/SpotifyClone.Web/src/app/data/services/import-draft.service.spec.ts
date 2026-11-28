import { TestBed } from '@angular/core/testing';
import { ImportDraft } from './import-draft.service';
import { OTHER_ARTIST, OWN_ALBUM, OWN_ARTIST, previewItem, readyPreview } from '../../testing/ingestion.fixtures';

describe('ImportDraft', () => {
  let draft: ImportDraft;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [ImportDraft] });
    draft = TestBed.inject(ImportDraft);
  });

  const names = () => draft.artists().map((artist) => `${artist.name}:${artist.state}`);
  /** Every track needs a genre and a mood; most tests aren't about that. */
  const tagAll = () =>
    draft.updateSongs(
      draft.songs().map((song) => song.externalId),
      { genreIds: ['g1'], moodIds: ['m1'] },
    );

  it('turns YouTube names into one artist and one album, matched where Stopify had them', () => {
    draft.load(readyPreview());
    tagAll();

    expect(names()).toEqual(['Aqua:existing']);
    const [aqua] = draft.artists();
    expect(aqua.option).toEqual(OWN_ARTIST);
    expect(draft.songs().every((song) => song.mainArtistIds[0] === aqua.id)).toBe(true);

    const [{ album, songCount }] = draft.albums();
    expect(album).toMatchObject({
      title: 'Aquarium',
      state: 'new',
      mainArtistIds: [aqua.id],
      cover: { kind: 'thumbnail', url: 'https://i.ytimg.com/vi/v1/hqdefault.jpg' },
    });
    expect(songCount).toBe(2);
    expect(draft.canSave()).toBe(true);
  });

  it('builds the request from the entities', () => {
    draft.load(readyPreview());
    tagAll();
    expect(draft.toRequest()).toEqual({
      artists: [{ key: 'artist-1', existingArtistId: 'artist-aqua', name: 'Aqua' }],
      albums: [
        {
          key: 'album-1',
          title: 'Aquarium',
          newMainArtistKeys: ['artist-1'],
          coverSourceUrl: 'https://i.ytimg.com/vi/v1/hqdefault.jpg',
        },
      ],
      items: [
        expect.objectContaining({
          externalId: 'v1',
          mainArtistKeys: ['artist-1'],
          featuredArtistKeys: [],
          albumKey: 'album-1',
          genreIds: ['g1'],
          moodIds: ['m1'],
        }),
        expect.objectContaining({ externalId: 'v2', title: 'Barbie Girl', albumKey: 'album-1' }),
      ],
    });
  });

  it('marks names that only looked like Stopify artists as unsure until chosen', () => {
    draft.load(
      readyPreview({
        resolutions: {
          artists: [{ name: 'Aqua', match: 'close', candidates: [OWN_ARTIST, OTHER_ARTIST] }],
          albums: [{ title: 'Aquarium', match: 'missing', candidates: [] }],
        },
      }),
    );
    tagAll();
    const [aqua] = draft.artists();
    expect(aqua.state).toBe('unsure');
    expect(draft.problems().map((problem) => problem.target)).toEqual([`artist:${aqua.id}`]);

    draft.resolveArtist(aqua.id, 'new');
    expect(names()).toEqual(['Aqua:new']);
    expect(draft.canSave()).toBe(true);
    expect(draft.toRequest().artists).toEqual([{ key: 'artist-1', name: 'Aqua' }]);
  });

  it('makes a YouTube name with no match a new artist straight away', () => {
    draft.load(
      readyPreview({
        items: [previewItem('v1', { mainArtists: ['René Dif'] })],
        resolutions: { artists: [{ name: 'René Dif', match: 'missing', candidates: [] }], albums: [] },
      }),
    );
    tagAll();
    expect(names()).toEqual(['René Dif:new']);
  });

  it('settles an unsure album on an existing one, or keeps it new', () => {
    draft.load(
      readyPreview({
        resolutions: {
          artists: [{ name: 'Aqua', match: 'matched', candidates: [OWN_ARTIST] }],
          albums: [{ title: 'Aquarium', match: 'close', candidates: [OWN_ALBUM] }],
        },
      }),
    );
    tagAll();
    const { album } = draft.albums()[0];
    expect(album.state).toBe('unsure');
    expect(draft.canSave()).toBe(false);

    draft.resolveAlbum(album.id, OWN_ALBUM);
    expect(draft.toRequest().albums).toEqual([{ key: 'album-1', existingAlbumId: 'album-aquarium', title: 'Aquarium' }]);
  });

  it('reuses one draft artist for the same Stopify artist or the same new name', () => {
    draft.load(readyPreview());
    tagAll();
    const aquaId = draft.artists()[0].id;
    expect(draft.useExistingArtist(OWN_ARTIST)).toBe(aquaId);

    const first = draft.createArtist('Lene Nystrøm');
    expect(draft.createArtist('  lene   nystrøm ')).toBe(first);
  });

  it('renames a new album in one place for all its songs', () => {
    draft.load(readyPreview());
    tagAll();
    const { album } = draft.albums()[0];
    draft.updateAlbum(album.id, { title: 'Aquarium (Remastered)' });
    expect(draft.toRequest().albums[0].title).toBe('Aquarium (Remastered)');
    expect(draft.toRequest().items.every((item) => item.albumKey === 'album-1')).toBe(true);
  });

  it('drops an album nobody uses any more and moves songs between albums', () => {
    draft.load(readyPreview());
    tagAll();
    const first = draft.albums()[0].album.id;
    const second = draft.createAlbum('Singles', draft.songs()[1]);
    draft.updateSong('v2', { albumId: second });
    expect(draft.albums().map(({ album }) => album.title)).toEqual(['Aquarium', 'Singles']);

    draft.moveSongsToAlbum(second, first);
    expect(draft.albums().map(({ album }) => album.title)).toEqual(['Aquarium']);
  });

  it('lists what keeps Save blocked on a new album', () => {
    draft.load(readyPreview({ items: [previewItem('v1', { thumbnailUrl: null })] }));
    tagAll();
    const { album } = draft.albums()[0];
    draft.updateAlbum(album.id, { mainArtistIds: [], title: 'A title far too long for an album' });

    expect(draft.problems().map((problem) => problem.message)).toEqual([
      '"A title far too long for an album" is longer than 25 characters, the limit for album titles.',
      '"A title far too long for an album" needs a main artist.',
      '"A title far too long for an album" needs a cover.',
    ]);
  });

  it("won't use someone else's artist as a main artist, but will as a featured one", () => {
    draft.load(readyPreview());
    tagAll();
    const other = draft.useExistingArtist(OTHER_ARTIST);
    draft.updateSong('v1', { featuredArtistIds: [other] });
    expect(draft.canSave()).toBe(true);

    draft.updateSong('v1', { mainArtistIds: [other] });
    expect(draft.problems()).toEqual([
      { target: `artist:${other}`, message: "Aqua Timez isn't your artist, so it can only be featured." },
    ]);
    // An artist can't be both main and featured on one song.
    expect(draft.songs()[0].featuredArtistIds).toEqual([]);
  });

  it('leaves songs imported before unticked and out of the request', () => {
    const previous = { externalId: 'v2', batchId: 'b0', trackId: 't0', importedAtUtc: '2026-11-01T00:00:00Z' };
    draft.load(readyPreview({ items: [previewItem('v1'), previewItem('v2', { previousImport: previous })] }));
    tagAll();

    expect(draft.songs().map((song) => song.included)).toEqual([true, false]);
    expect(draft.toRequest().items.map((item) => item.externalId)).toEqual(['v1']);
  });

  it('needs a genre and a mood on every ticked song, counted together', () => {
    draft.load(readyPreview());
    draft.updateSong('v1', { genreIds: ['g1'] });

    expect(draft.problems()).toEqual([
      { target: 'genres', message: '1 song needs a genre.' },
      { target: 'moods', message: '2 songs need a mood.' },
    ]);
  });

  it('sorts genres and moods by name', () => {
    draft.setTagOptions(
      [
        { id: 'g2', name: 'Rock' },
        { id: 'g1', name: 'Hip-Hop' },
      ],
      [{ id: 'm1', name: 'Chill' }],
    );
    expect(draft.genres().map((genre) => genre.name)).toEqual(['Hip-Hop', 'Rock']);
  });

  it('moves songs within bounds', () => {
    draft.load(readyPreview());
    tagAll();
    draft.moveSong('v2', -1);
    expect(draft.songs().map((song) => song.externalId)).toEqual(['v2', 'v1']);
    draft.moveSong('v2', -1);
    expect(draft.songs().map((song) => song.externalId)).toEqual(['v2', 'v1']);
  });
});
