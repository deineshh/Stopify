import { Injectable, inject } from '@angular/core';
import { Observable, map, of, switchMap } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { orElse } from '@core/api/or-else';
import { AlbumSummaryDto } from '../api/catalog.dtos';
import { albumToCard, toRef } from '../api/catalog.mappers';
import { MixesApi } from '../api/mixes-api';
import { MixDto } from '../api/playback.dtos';
import { EntityRef, MediaCard, Track } from '../models/catalog.models';
import { Mix, MixType, MixView } from '../models/mix.models';
import { TrackLookup } from './track-lookup.service';

export interface MadeForYou {
  mixes: readonly Mix[];
  /** Albums the user might like. */
  albums: readonly MediaCard[];
}

const TYPES: Record<MixDto['type'], MixType> = { Daily: 'daily', OnRepeat: 'onRepeat', Discover: 'discover' };

const RECOMMENDED_ALBUMS = 12;
const ARTISTS_TO_NAME = 3;

/** The mixes and recommendations made for the user from what they listen to. */
@Injectable({ providedIn: 'root' })
export class MixesService {
  private readonly api = inject(MixesApi);
  private readonly lookup = inject(TrackLookup);

  /** Nothing until the user has played a few songs. */
  getMadeForYou(): Observable<MadeForYou> {
    return this.api.mixes().pipe(
      switchMap((dtos) => {
        const mixes = dtos.map(
          ({ id, type, number, artists, cover }): Mix => ({
            id,
            type: TYPES[type],
            number,
            artists: artists.map(toRef),
            cover: imageUrl(cover?.imageId),
          }),
        );
        // They come from the mixes, so there are none without them.
        const albums$ = mixes.length
          ? this.api.recommendedAlbums(RECOMMENDED_ALBUMS).pipe(orElse<AlbumSummaryDto[]>([]))
          : of([]);
        return albums$.pipe(map((albums) => ({ mixes, albums: albums.map(albumToCard) })));
      }),
      orElse<MadeForYou>({ mixes: [], albums: [] }),
    );
  }

  getMix(id: string): Observable<MixView> {
    return this.api.mix(id).pipe(
      switchMap((mix) =>
        this.lookup.tracks(mix.tracks).pipe(
          map(
            (tracks): MixView => ({
              id: mix.id,
              type: TYPES[mix.type],
              number: mix.number,
              artists: firstArtists(tracks),
              cover: tracks[0]?.cover ?? imageUrl(null),
              tracks,
              totalDurationSeconds: tracks.reduce((total, track) => total + track.durationSeconds, 0),
            }),
          ),
        ),
      ),
    );
  }

  /** Enough of a mix to name it. */
  getMixInfo(id: string): Observable<Pick<Mix, 'id' | 'type' | 'number'>> {
    return this.api.mix(id).pipe(map((mix) => ({ id: mix.id, type: TYPES[mix.type], number: mix.number })));
  }
}

function firstArtists(tracks: readonly Track[]): EntityRef[] {
  const artists = new Map(tracks.flatMap((track) => track.artists.slice(0, 1)).map((artist) => [artist.id, artist]));
  return [...artists.values()].slice(0, ARTISTS_TO_NAME);
}
