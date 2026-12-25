import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, throwError } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { Connection } from '@core/connection/connection';
import { CatalogApi } from '../api/catalog-api';
import { MixesApi } from '../api/mixes-api';
import { CollectionKind } from '../models/player.models';
import { DownloadStore } from './downloads/download-store';

/** As many as the API queues when an artist, a genre or a mood is played. */
const MAX_TOP_TRACKS = 100;

/** The ids of the songs that something plays, in order. */
@Injectable({ providedIn: 'root' })
export class CollectionTracks {
  private readonly catalog = inject(CatalogApi);
  private readonly mixes = inject(MixesApi);
  private readonly downloads = inject(DownloadStore);
  private readonly connection = inject(Connection);

  /** Without a connection, the ones that are downloaded. */
  ids({ kind, id }: { kind: CollectionKind; id: string }): Observable<string[]> {
    const downloaded = kind === 'album' || kind === 'playlist' ? this.downloads.find({ kind, id }) : undefined;
    if (!downloaded) {
      return this.load(kind, id);
    }
    const ids = downloaded.view.tracks.map((track) => track.id).filter((trackId) => this.downloads.has(trackId));
    return this.connection.online()
      ? this.load(kind, id).pipe(
          catchError((error: unknown) => (toApiError(error).isNetworkError ? of(ids) : throwError(() => error))),
        )
      : of(ids);
  }

  private load(kind: CollectionKind, id: string): Observable<string[]> {
    switch (kind) {
      case 'album':
        return this.catalog
          .album(id)
          .pipe(map((album) => album.tracks.filter((track) => track.status !== 'draft').map((track) => track.id)));
      case 'playlist':
        return this.catalog
          .playlist(id)
          .pipe(map(({ tracks }) => [...tracks].sort((a, b) => a.position - b.position).map((track) => track.id)));
      case 'artist':
        return this.catalog.artistTopTracks(id, MAX_TOP_TRACKS).pipe(map((tracks) => tracks.map((track) => track.id)));
      case 'genre':
      case 'mood':
        return this.catalog
          .genreTopTracks(kind, id, MAX_TOP_TRACKS)
          .pipe(map((tracks) => tracks.map((track) => track.id)));
      case 'mix':
        return this.mixes.mix(id).pipe(map((mix) => mix.tracks.map((track) => track.id)));
      case 'radio':
        return of([]); // Its order is random already.
    }
  }
}
