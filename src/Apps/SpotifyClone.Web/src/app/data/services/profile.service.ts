import { Injectable, inject } from '@angular/core';
import { Observable, catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { PLACEHOLDER_AVATAR, imageUrl } from '@core/api/media';
import { orElse } from '@core/api/or-else';
import { AuthStore } from '@core/auth/auth.store';
import { CatalogApi } from '../api/catalog-api';
import { PlaylistSummaryDto } from '../api/catalog.dtos';
import { artistToCard, playlistToCard } from '../api/catalog.mappers';
import { PlaybackApi } from '../api/playback-api';
import { UsersApi } from '../api/users-api';
import { MediaCard, Track } from '../models/catalog.models';
import { ProfileView, TopItems, UserRole } from '../models/profile.models';
import { PhotoUploads } from './photo-uploads.service';
import { TrackLookup } from './track-lookup.service';

const PLAYLISTS_LIMIT = 50;
const TOP_ARTISTS = 10;
const TOP_TRACKS = 5;

/**
 * Profile pages, and changing one's own profile. Changes are read back into `AuthStore`, which
 * everything that shows the user follows. Their errors are passed on for the edit dialog to show.
 */
@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly users = inject(UsersApi);
  private readonly catalog = inject(CatalogApi);
  private readonly playback = inject(PlaybackApi);
  private readonly lookup = inject(TrackLookup);
  private readonly photos = inject(PhotoUploads);
  private readonly auth = inject(AuthStore);

  getProfile(id: string): Observable<ProfileView> {
    return forkJoin({
      user: this.users.user(id),
      playlists: this.catalog.playlists({ ownerId: id, isPublic: true }, { pageSize: PLAYLISTS_LIMIT }).pipe(
        map(({ items, totalCount }) => ({ items, totalCount })),
        orElse<{ items: PlaylistSummaryDto[]; totalCount: number }>({ items: [], totalCount: 0 }),
      ),
    }).pipe(
      map(({ user, playlists }) => ({
        id: user.id,
        name: user.displayName,
        role: user.role,
        avatar: imageUrl(user.avatar?.imageId, PLACEHOLDER_AVATAR),
        playlists: playlists.items.map(playlistToCard),
        playlistCount: playlists.totalCount,
      })),
    );
  }

  /** The signed-in user's own. What fails to load is left out. */
  getTopItems(): Observable<TopItems> {
    return forkJoin({
      artists: this.playback.topArtists(TOP_ARTISTS).pipe(
        map((artists) => artists.map(artistToCard)),
        orElse<MediaCard[]>([]),
      ),
      tracks: this.playback.topTracks(TOP_TRACKS).pipe(
        switchMap((tracks) => this.lookup.tracks(tracks)),
        orElse<Track[]>([]),
      ),
    });
  }

  rename(name: string): Observable<void> {
    return this.change((id) => this.users.rename(id, name));
  }

  /** Fails with a `PhotoUploadError`. */
  changePhoto(file: File): Observable<void> {
    return this.change((id) => this.photos.upload(file, (image) => this.users.linkAvatar(id, image)));
  }

  removePhoto(): Observable<void> {
    return this.change((id) => this.users.removeAvatar(id));
  }

  /** What another user may do. Only for admins. */
  changeRole(userId: string, role: UserRole): Observable<void> {
    return this.users.changeRole(userId, role);
  }

  private change(run: (userId: string) => Observable<void>): Observable<void> {
    return run(this.auth.user()?.id ?? '').pipe(
      switchMap(() => this.auth.reloadUser()),
      map(() => undefined),
    );
  }
}
