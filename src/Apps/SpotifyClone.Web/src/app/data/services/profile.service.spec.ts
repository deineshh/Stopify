import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { firstValueFrom, of } from 'rxjs';
import { MediaApi } from '../api/media-api';
import { ProfileService } from './profile.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { albumDto, artistDto, trackDto } from '../../testing/catalog.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('ProfileService', () => {
  function setup() {
    const auth = mockAuthStore('authenticated');
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    return { service: TestBed.inject(ProfileService), http: TestBed.inject(HttpTestingController), auth: auth.mock };
  }

  const anna = { id: 'u2', displayName: 'Anna', role: 'listener', avatar: null };

  it('gets a profile with its public playlists', async () => {
    const { service, http } = setup();
    const result = firstValueFrom(service.getProfile('u2'));
    http.expectOne('/api/v1/users/u2').flush(anna);
    const playlists = http.expectOne((req) => req.url === '/api/v1/playlists');
    expect(playlists.request.params.get('ownerId')).toBe('u2');
    expect(playlists.request.params.get('isPublic')).toBe('true');
    playlists.flush([]);
    const bea = { id: 'u3', displayName: 'Bea', avatar: null };
    http
      .expectOne((req) => req.url === '/api/v1/users/u2/followers')
      .flush([{ user: bea, followedAtUtc: '2026-12-25T10:00:00Z' }]);
    http.expectOne((req) => req.url === '/api/v1/users/u2/following').flush([]);
    expect(await result).toEqual({
      id: 'u2',
      name: 'Anna',
      role: 'listener',
      avatar: '/assets/images/person.svg',
      playlists: [],
      playlistCount: 0,
      followers: [
        { id: 'u3', kind: 'profile', title: 'Bea', cover: '/assets/images/person.svg', shape: 'circle', text: ['Profile'] },
      ],
      followerCount: 1,
      following: [],
      followingCount: 0,
    });
  });

  it('shows the profile when its playlists and followers fail to load', async () => {
    const { service, http } = setup();
    const result = firstValueFrom(service.getProfile('u2'));
    http.expectOne('/api/v1/users/u2').flush({ ...anna, avatar: { imageId: 'a', width: 1, height: 1 } });
    http.expectOne((req) => req.url === '/api/v1/playlists').flush(null, { status: 500, statusText: 'Error' });
    for (const request of http.match((req) => req.url.startsWith('/api/v1/users/u2/'))) {
      request.flush(null, { status: 500, statusText: 'Error' });
    }
    expect(await result).toMatchObject({ name: 'Anna', avatar: '/images/a/image.webp', playlistCount: 0, followerCount: 0 });
  });

  it('gets what the user has played the most', async () => {
    const { service, http } = setup();
    const result = firstValueFrom(service.getTopItems());
    http.expectOne((req) => req.url === '/api/v1/me/top/artists').flush([artistDto('desh')]);
    http.expectOne((req) => req.url === '/api/v1/me/top/tracks').flush([trackDto('t1')]);
    http.expectOne('/api/v1/albums/a1').flush(albumDto('a1'));
    const { artists, tracks } = await result;
    expect(artists.map((artist) => artist.title)).toEqual(['DESH']);
    expect(tracks.map((track) => [track.id, track.album.name])).toEqual([['t1', 'Album a1']]);
  });

  it('changes the name, then reads the user again', async () => {
    const { service, http, auth } = setup();
    const done = firstValueFrom(service.rename('Aqua'));
    const req = http.expectOne('/api/v1/users/u1/profile');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ displayName: 'Aqua' });
    expect(auth.reloadUser).not.toHaveBeenCalled();
    req.flush(null);
    await done;
    expect(auth.reloadUser).toHaveBeenCalled();
  });

  it('changes and removes the photo', async () => {
    const { service, http, auth } = setup();
    const media = TestBed.inject(MediaApi);
    vi.spyOn(media, 'uploadImage').mockReturnValue(of('img1'));
    vi.spyOn(media, 'waitForImage').mockReturnValue(
      of({ imageId: 'img1', width: 640, height: 640, fileType: 'webp', sizeInBytes: 1234 }),
    );
    const changed = firstValueFrom(service.changePhoto(new File(['x'], 'me.jpg', { type: 'image/jpeg' })));
    const link = http.expectOne('/api/v1/users/u1/avatar');
    expect(link.request.method).toBe('PUT');
    expect(link.request.body).toMatchObject({ imageId: 'img1', imageWidth: 640 });
    link.flush(null);
    await changed;

    const removed = firstValueFrom(service.removePhoto());
    const remove = http.expectOne('/api/v1/users/u1/avatar');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
    await removed;
    expect(auth.reloadUser).toHaveBeenCalledTimes(2);
  });
});
