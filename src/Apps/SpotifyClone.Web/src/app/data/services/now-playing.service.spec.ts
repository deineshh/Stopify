import { TestBed } from '@angular/core/testing';
import { LayoutStore } from '@core/layout/layout.store';
import { NowPlayingService } from './now-playing.service';
import { playbackTestBed } from '../../testing/playback.harness';
import { albumDto, artistDto, trackDto } from '../../testing/catalog.fixtures';

describe('NowPlayingService', () => {
  function setup() {
    const bed = playbackTestBed();
    const service = TestBed.inject(NowPlayingService);
    return { ...bed, service, layout: TestBed.inject(LayoutStore) };
  }

  it('loads nothing until something plays', () => {
    const { service, http } = setup();
    TestBed.tick();
    http.expectNone((r) => r.url.includes('/queue') || r.url.includes('/artists/'));
    expect(service.context()).toBeNull();
    expect(service.queue()).toEqual([]);
  });

  it('names the context, spotlights the first artist and loads the queue', async () => {
    const { service, http, startPlaying, settle } = setup();
    await startPlaying({ kind: 'playlist', id: 'p1' }, 't1');
    TestBed.tick();

    http.expectOne('/api/v1/playlists/p1').flush({
      id: 'p1',
      name: 'Road trip',
      description: null,
      ownerId: 'u1',
      isPublic: true,
      customCoverImageId: null,
      generatedCoverImageIds: [],
      collaborators: [],
      tracks: [],
    });
    http.expectOne('/api/v1/artists/desh').flush({
      id: 'desh',
      name: 'DESH',
      bio: '  Hungarian rapper.  ',
      ownerId: null,
      status: 'Verified',
      avatar: { imageId: 'avatar', width: 1, height: 1, fileType: 'webp', sizeInBytes: 1 },
      banner: null,
      gallery: [],
    });
    http.expectOne('/api/v1/me/playback/queue').flush({
      currentTrack: trackDto('t1'),
      tracksInQueue: [trackDto('t2', 'a2'), trackDto('t3', 'a2')],
    });
    http.expectOne('/api/v1/albums/a2').flush(albumDto('a2', 'Aziverzum'));
    await settle();

    expect(service.context()).toEqual({ name: 'Road trip', link: ['/playlist', 'p1'] });
    expect(service.artist()).toEqual({
      artist: { id: 'desh', name: 'DESH' },
      avatar: '/images/avatar/image.webp',
      bio: 'Hungarian rapper.',
      verified: true,
    });
    expect(service.queue().map((t) => [t.id, t.album.name])).toEqual([
      ['t2', 'Aziverzum'],
      ['t3', 'Aziverzum'],
    ]);
    expect(service.next()?.id).toBe('t2');
  });

  it('links to the artist, the mood or the search it plays from', async () => {
    const { service, http, player, settle } = setup();
    player.context.set({ kind: 'artist', id: 'desh' });
    TestBed.tick();
    http.expectOne('/api/v1/artists/desh').flush({ ...artistDto('desh', 'DESH'), bio: null, banner: null, gallery: [] });
    await settle();
    expect(service.context()).toEqual({ name: 'DESH', link: ['/artist', 'desh'] });

    player.context.set({ kind: 'mood', id: 'm1' });
    TestBed.tick();
    http.expectOne('/api/v1/moods/m1').flush({ id: 'm1', name: 'Energetic', cover: null });
    await settle();
    expect(service.context()).toEqual({ name: 'Energetic', link: ['/mood', 'm1'] });

    player.context.set({ kind: 'radio', id: 't9' });
    TestBed.tick();
    http.expectOne('/api/v1/tracks/t9').flush(trackDto('t9', 'a9'));
    http.expectOne('/api/v1/albums/a9').flush(albumDto('a9'));
    await settle();
    expect(service.context()).toEqual({ name: 'Song t9 Radio', link: ['/album', 'a9'] });

    player.context.set({ kind: 'mix', id: 'x1' });
    TestBed.tick();
    http.expectOne('/api/v1/me/mixes/x1').flush({ id: 'x1', type: 'Daily', number: 3, tracks: [] });
    await settle();
    expect(service.context()).toEqual({ name: 'Daily Mix 3', link: ['/mix', 'x1'] });

    player.context.set({ kind: 'search', query: 'pan', trackIds: ['t1'] });
    await settle();
    expect(service.context()).toEqual({ name: '“pan” in Search', link: ['/search', 'pan'] });

    // A search from before the page was loaded.
    player.context.set({ kind: 'search', trackIds: ['t1'] });
    await settle();
    expect(service.context()).toEqual({ name: 'Search', link: null });
  });

  it('skips the queue while both panels are closed', async () => {
    const { http, startPlaying, layout } = setup();
    TestBed.tick(); // the layout opens the panel on desktop first
    layout.closeRightPanel();
    await startPlaying({ kind: 'album', id: 'a1' }, 't1');
    TestBed.tick();
    http.expectOne('/api/v1/albums/a1');
    http.expectOne('/api/v1/artists/desh');
    http.expectNone('/api/v1/me/playback/queue');
  });
});
