import { Injectable, inject } from '@angular/core';
import { Observable, catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { CatalogApi } from '../api/catalog-api';
import { albumToCard, albumTracks, albumTypeLabel, trackToViewModel } from '../api/catalog.mappers';
import { AlbumView, ArtistView, PlaylistView } from '../models/collection.models';
import { MediaCard, MediaShelf, Track } from '../models/catalog.models';
import { TrackLookup } from './track-lookup.service';

const MORE_BY_LIMIT = 10;
const POPULAR_TRACKS_LIMIT = 10;

/** Playlist, album and artist pages: one call per page, composed from the API's endpoints. */
@Injectable({ providedIn: 'root' })
export class CollectionService {
  private readonly api = inject(CatalogApi);
  private readonly lookup = inject(TrackLookup);

  /** Playlist details only list track ids, so the tracks and their albums are looked up. Deleted ones are skipped. */
  getPlaylist(id: string): Observable<PlaylistView> {
    return this.api.playlist(id).pipe(
      switchMap((playlist) => {
        const ordered = [...playlist.tracks].sort((a, b) => a.position - b.position);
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
            tracks,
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

  getAlbum(id: string): Observable<AlbumView> {
    return this.api.album(id).pipe(
      switchMap((album) => {
        const tracks = albumTracks(album);
        const mainArtist = album.mainArtists[0];
        const moreBy$ = mainArtist
          ? this.api.albums({ mainArtistIds: [mainArtist.id] }, { pageSize: MORE_BY_LIMIT + 1 }).pipe(
              map((page) => page.items.filter((other) => other.id !== album.id).slice(0, MORE_BY_LIMIT)),
              catchError(() => of([])),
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
          tracks: this.api.tracks({ mainArtistIds: [id] }, { pageSize: POPULAR_TRACKS_LIMIT }).pipe(
            map((page) => page.items.map((track) => trackToViewModel(track))),
            catchError(() => of<Track[]>([])),
          ),
          albums: this.api.albums({ mainArtistIds: [id] }, { pageSize: 20 }).pipe(
            map((page) => page.items),
            catchError(() => of([])),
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
