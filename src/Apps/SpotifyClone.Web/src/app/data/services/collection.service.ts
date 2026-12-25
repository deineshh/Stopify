import { Injectable, inject } from '@angular/core';
import { Observable, catchError, defer, filter, forkJoin, map, merge, of, switchMap, take, throwError } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { imageUrl } from '@core/api/media';
import { orElse } from '@core/api/or-else';
import { Connection } from '@core/connection/connection';
import { CatalogApi } from '../api/catalog-api';
import { AlbumSummaryDto } from '../api/catalog.dtos';
import { albumToCard, albumTracks, albumTypeLabel, trackToViewModel } from '../api/catalog.mappers';
import { AlbumView, ArtistView, PlaylistView } from '../models/collection.models';
import { MediaCard, MediaShelf, Track } from '../models/catalog.models';
import { DownloadStore } from './downloads/download-store';
import { TrackLookup } from './track-lookup.service';

const MORE_BY_LIMIT = 10;
const POPULAR_TRACKS_LIMIT = 10;

/**
 * Playlist, album and artist pages: one call per page, composed from the API's endpoints. Without
 * a connection, downloaded ones are shown as they were when they were last loaded.
 */
@Injectable({ providedIn: 'root' })
export class CollectionService {
  private readonly api = inject(CatalogApi);
  private readonly lookup = inject(TrackLookup);
  private readonly downloads = inject(DownloadStore);
  private readonly connection = inject(Connection);

  getPlaylist(id: string): Observable<PlaylistView> {
    return this.orDownloaded(this.loadPlaylist(id), () => {
      const downloaded = this.downloads.find({ kind: 'playlist', id });
      return downloaded?.kind === 'playlist' ? downloaded.view : undefined;
    });
  }

  getAlbum(id: string): Observable<AlbumView> {
    return this.orDownloaded(this.loadAlbum(id), () => {
      const downloaded = this.downloads.find({ kind: 'album', id });
      return downloaded?.kind === 'album' ? downloaded.view : undefined;
    });
  }

  /** The latest one follows once there's a connection. */
  private orDownloaded<T>(latest: Observable<T>, find: () => T | undefined): Observable<T> {
    const downloaded = this.downloads.opened.pipe(
      take(1),
      map(find),
      filter((view) => view !== undefined),
    );
    const offline = defer(() => merge(downloaded, this.connection.whenOnline().pipe(switchMap(() => latest))));
    return defer(() =>
      this.connection.online()
        ? latest.pipe(
            catchError((error: unknown) =>
              toApiError(error).isNetworkError && !this.connection.online() ? offline : throwError(() => error),
            ),
          )
        : offline,
    );
  }

  /** Playlist details only list track ids, so the tracks and their albums are looked up. Deleted ones are skipped. */
  private loadPlaylist(id: string): Observable<PlaylistView> {
    return this.api.playlist(id).pipe(
      switchMap((playlist) => {
        const ordered = [...playlist.tracks].sort((a, b) => a.position - b.position);
        const addedAt = new Map(ordered.map((track) => [track.id, track.addedAtUtc]));
        return this.lookup.tracksByIds(ordered.map((track) => track.id)).pipe(
          map((tracks): PlaylistView => ({
            id: playlist.id,
            title: playlist.name,
            description: playlist.description,
            cover: imageUrl(playlist.customCoverImageId?.imageId ?? playlist.generatedCoverImageIds[0]),
            hasCustomCover: !!playlist.customCoverImageId,
            isPublic: playlist.isPublic,
            ownerId: playlist.ownerId,
            ownerName: playlist.ownerName,
            tracks: tracks.map((track) => ({ ...track, addedAt: addedAt.get(track.id) })),
            trackIds: ordered.map((track) => track.id),
            collaborators: playlist.collaborators.map((collaborator) => ({
              id: collaborator.id,
              name: collaborator.name,
              avatar: collaborator.avatarImageId ? imageUrl(collaborator.avatarImageId) : null,
            })),
            totalDurationSeconds: sumDurations(tracks),
          })),
        );
      }),
    );
  }

  private loadAlbum(id: string): Observable<AlbumView> {
    return this.api.album(id).pipe(
      switchMap((album) => {
        const tracks = albumTracks(album);
        const mainArtist = album.mainArtists[0];
        const moreBy$ = mainArtist
          ? this.api.albums({ mainArtistIds: [mainArtist.id] }, { pageSize: MORE_BY_LIMIT + 1 }).pipe(
              map((page) => page.items.filter((other) => other.id !== album.id).slice(0, MORE_BY_LIMIT)),
              orElse<AlbumSummaryDto[]>([]),
            )
          : of([]);
        return moreBy$.pipe(
          map((others): AlbumView => ({
            id: album.id,
            title: album.title,
            typeLabel: albumTypeLabel(album.type),
            cover: imageUrl(album.cover?.imageId),
            artists: album.mainArtists.map(({ id: artistId, name }) => ({ id: artistId, name })),
            releaseDate: album.releaseDate,
            tracks,
            totalDurationSeconds: sumDurations(tracks),
            moreBy: others.length
              ? {
                  id: 'more-by',
                  title: `More by ${mainArtist!.name}`,
                  more: { label: 'See discography', link: ['/artist', mainArtist!.id] },
                  items: others.map(albumToCard),
                }
              : null,
          })),
        );
      }),
    );
  }

  getArtist(id: string): Observable<ArtistView> {
    return this.api.artist(id).pipe(
      switchMap((artist) =>
        forkJoin({
          tracks: this.api.artistTopTracks(id, POPULAR_TRACKS_LIMIT).pipe(
            map((tracks) => tracks.map((track) => trackToViewModel(track))),
            orElse<Track[]>([]),
          ),
          albums: this.api.albums({ mainArtistIds: [id] }, { pageSize: 20 }).pipe(
            map((page) => page.items),
            orElse<AlbumSummaryDto[]>([]),
          ),
        }).pipe(
          map(({ tracks, albums }): ArtistView => {
            // Album covers double as track artwork in the "Popular" list.
            const covers = new Map(albums.map((album) => [album.id, album]));
            return {
              id: artist.id,
              name: artist.name,
              bio: artist.bio,
              avatar: imageUrl(artist.avatar?.imageId),
              verified: artist.status.toLowerCase() === 'verified',
              popularTracks: tracks.map((track) => {
                const album = covers.get(track.album.id);
                return album
                  ? { ...track, album: { id: album.id, name: album.title }, cover: imageUrl(album.cover?.imageId) }
                  : track;
              }),
              discography: albums.length ? toDiscography(albums.map(albumToCard)) : null,
            };
          }),
        ),
      ),
    );
  }
}

/** With chips only when there's something to tell apart. */
function toDiscography(items: MediaCard[]): MediaShelf {
  const albums = items.filter((item) => item.kind === 'album').length;
  return {
    id: 'discography',
    title: 'Discography',
    filters:
      albums > 0 && albums < items.length
        ? [{ label: 'All' }, { label: 'Albums', kinds: ['album'] }, { label: 'Singles and EPs', kinds: ['single', 'ep'] }]
        : undefined,
    items,
  };
}

function sumDurations(tracks: readonly Track[]): number {
  return tracks.reduce((total, track) => total + track.durationSeconds, 0);
}
