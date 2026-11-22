import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ImportDraft } from './import-draft.service';
import { OTHER_ARTIST, OWN_ALBUM, OWN_ARTIST, previewItem, readyPreview } from '../../testing/ingestion.fixtures';

describe('ImportDraft', () => {
  let draft: ImportDraft;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [ImportDraft, provideHttpClient(), provideHttpClientTesting()] });
    draft = TestBed.inject(ImportDraft);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('picks clear matches straight away and blocks Save on what is left', () => {
    draft.load(readyPreview());

    expect(draft.songs().map((song) => song.externalId)).toEqual(['v1', 'v2']);
    const [aqua] = draft.artists();
    expect(aqua).toMatchObject({ name: 'Aqua', match: 'matched', songCount: 2, usedAsMain: true });
    expect(aqua.choice).toEqual({ kind: 'existing', option: OWN_ARTIST });

    const [album] = draft.albums();
    expect(album).toMatchObject({ title: 'Aquarium', match: 'missing', choice: null, songCount: 2 });
    expect(draft.canSave()).toBe(false);
    expect(draft.problems().map((problem) => problem.target)).toEqual(['album:aquarium']);
  });

  it('creates a new album with its first song\'s artist and thumbnail, then allows Save', () => {
    draft.load(readyPreview());
    draft.createAlbum('aquarium');

    expect(draft.albums()[0].choice).toEqual({
      kind: 'new',
      mainArtists: ['Aqua'],
      cover: { kind: 'thumbnail', url: 'https://i.ytimg.com/vi/v1/hqdefault.jpg' },
    });
    expect(draft.canSave()).toBe(true);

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
        expect.objectContaining({ externalId: 'v1', mainArtistKeys: ['artist-1'], albumKey: 'album-1', featuredArtistKeys: [] }),
        expect.objectContaining({ externalId: 'v2', title: 'Barbie Girl', albumKey: 'album-1' }),
      ],
    });
  });

  it('needs a main artist and a cover for a new album', () => {
    draft.load(readyPreview({ items: [previewItem('v1', { thumbnailUrl: null })] }));
    draft.createAlbum('aquarium');
    draft.updateNewAlbum('aquarium', { mainArtists: [] });

    expect(draft.problems().map((problem) => problem.message)).toEqual([
      '"Aquarium" needs a main artist.',
      '"Aquarium" needs a cover.',
    ]);
  });

  it('leaves songs imported before unticked and out of the request', () => {
    const previous = { externalId: 'v2', batchId: 'b0', trackId: 't0', importedAtUtc: '2026-11-01T00:00:00Z' };
    draft.load(readyPreview({ items: [previewItem('v1'), previewItem('v2', { previousImport: previous })] }));
    draft.chooseAlbum('aquarium', { kind: 'existing', option: OWN_ALBUM });

    expect(draft.songs().map((song) => song.included)).toEqual([true, false]);
    expect(draft.toRequest().items.map((item) => item.externalId)).toEqual(['v1']);
    expect(draft.toRequest().albums).toEqual([{ key: 'album-1', existingAlbumId: 'album-aquarium', title: 'Aquarium' }]);
  });

  it("won't use someone else's artist as a main artist, but will as a featured one", () => {
    draft.load(readyPreview());
    draft.chooseAlbum('aquarium', { kind: 'existing', option: OWN_ALBUM });
    draft.chooseArtist('aqua', { kind: 'existing', option: OTHER_ARTIST });
    expect(draft.problems()).toEqual([
      { target: 'artist:aqua', message: "Aqua Timez isn't your artist, so it can only be featured." },
    ]);

    draft.updateSongs(['v1', 'v2'], { mainArtists: ['Me'], featuredArtists: ['Aqua'] });
    draft.chooseArtist('me', { kind: 'new' });
    expect(draft.canSave()).toBe(true);
    expect(draft.toRequest().items[0]).toMatchObject({ mainArtistKeys: ['artist-1'], featuredArtistKeys: ['artist-2'] });
  });

  it('looks up names typed later and blocks Save while it does', () => {
    draft.load(readyPreview());
    draft.chooseAlbum('aquarium', { kind: 'existing', option: OWN_ALBUM });
    draft.updateSong('v2', { featuredArtists: ['René Dif'] });

    draft.checkNewNames().subscribe();
    expect(draft.isChecking()).toBe(true);
    expect(draft.canSave()).toBe(false);

    const request = http.expectOne('/api/v1/imports/resolutions');
    expect(request.request.body).toEqual({ artistNames: ['René Dif'], albumTitles: [] });
    request.flush({ artists: [{ name: 'René Dif', match: 'missing', candidates: [] }], albums: [] });

    expect(draft.isChecking()).toBe(false);
    expect(draft.artists().find((artist) => artist.key === 'rené dif')?.match).toBe('missing');
    expect(draft.canSave()).toBe(false);
    draft.chooseArtist('rené dif', { kind: 'new' });
    expect(draft.canSave()).toBe(true);
  });

  it('treats differently typed spellings of a name as one artist', () => {
    draft.load(readyPreview());
    draft.updateSong('v2', { mainArtists: ['  aQua '] });
    expect(draft.artists().length).toBe(1);
    expect(draft.artists()[0].songCount).toBe(2);
  });

  it('moves songs within bounds', () => {
    draft.load(readyPreview());
    draft.moveSong('v2', -1);
    expect(draft.songs().map((song) => song.externalId)).toEqual(['v2', 'v1']);
    draft.moveSong('v2', -1);
    expect(draft.songs().map((song) => song.externalId)).toEqual(['v2', 'v1']);
  });
});
