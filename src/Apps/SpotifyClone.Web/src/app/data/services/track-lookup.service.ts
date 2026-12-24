import { Injectable, inject } from '@angular/core';
import { Observable, catchError, forkJoin, map, of, shareReplay, switchMap, tap } from 'rxjs';
import { CatalogApi } from '../api/catalog-api';
import { AlbumDetailsDto, AlbumSummaryDto, TrackDetailsDto, TrackSummaryDto } from '../api/catalog.dtos';
import { trackToViewModel } from '../api/catalog.mappers';
import { Track } from '../models/catalog.models';

type Album = AlbumDetailsDto | AlbumSummaryDto;

/**
 * Turns track ids and track DTOs into `Track`s with their album's title and cover. The player,
 * the queue and playlists show the same albums over and over, so they are fetched once and cached.
 */
@Injectable({ providedIn: 'root' })
export class TrackLookup {
  private readonly catalog = inject(CatalogApi);
  private readonly albums = new Map<string, Observable<Album | null>>();

  track(id: string): Observable<Track> {
    return this.catalog.track(id).pipe(switchMap((dto) => this.withAlbum(dto)));
  }

  /** Keeps the order; ones that don't exist (any more) are left out. */
  tracksByIds(ids: readonly string[]): Observable<Track[]> {
    return this.catalog.tracksByIds(ids).pipe(switchMap((dtos) => this.tracks(dtos)));
  }

  /** Keeps the order; the albums are looked up together. */
  tracks(dtos: readonly (TrackDetailsDto | TrackSummaryDto)[]): Observable<Track[]> {
    if (!dtos.length) {
      return of([]);
    }
    this.requestAlbums(dtos.flatMap(({ albumId }) => (albumId && !this.albums.has(albumId) ? [albumId] : [])));
    return forkJoin(dtos.map((dto) => this.withAlbum(dto)));
  }

  private withAlbum(dto: TrackDetailsDto | TrackSummaryDto): Observable<Track> {
    return (dto.albumId ? this.album(dto.albumId) : of(null)).pipe(
      map((album) =>
        trackToViewModel(dto, album ? { id: album.id, title: album.title, coverImageId: album.cover?.imageId } : undefined),
      ),
    );
  }

  private album(id: string): Observable<Album | null> {
    return this.albums.get(id) ?? this.remember(id, this.catalog.album(id));
  }

  /** One request for several albums; a single one is left to `album`. */
  private requestAlbums(ids: readonly string[]): void {
    const missing = [...new Set(ids)];
    if (missing.length > 1) {
      const albums = this.catalog.albumsByIds(missing).pipe(shareReplay(1));
      missing.forEach((id) => this.remember(id, albums.pipe(map((list) => list.find((album) => album.id === id) ?? null))));
    }
  }

  /** Caches a request; one that brought nothing is made again the next time. */
  private remember(id: string, request: Observable<Album | null>): Observable<Album | null> {
    const album = request.pipe(
      catchError(() => of(null)),
      tap((result) => {
        if (!result) {
          this.albums.delete(id);
        }
      }),
      shareReplay(1),
    );
    this.albums.set(id, album);
    return album;
  }
}
