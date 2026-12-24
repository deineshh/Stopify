import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { fetchAllPages } from '@core/api/pagination';
import { ArtistSummaryDto } from '../api/catalog.dtos';
import { LibraryApi } from '../api/library-api';
import { LibraryItem } from '../models/library.models';
import { LibraryEntries } from './library-entries';

/** The artists the signed-in user follows (the Follow buttons). */
@Injectable({ providedIn: 'root' })
export class FollowedArtists extends LibraryEntries {
  private readonly api = inject(LibraryApi);

  protected override load(): Observable<LibraryItem[]> {
    return fetchAllPages((page) => this.api.followedArtists(page)).pipe(
      map((followed) => followed.map(({ artist }) => toLibraryItem(artist))),
    );
  }

  protected override add(id: string): Observable<void> {
    return this.api.followArtist(id);
  }

  protected override remove(id: string): Observable<void> {
    return this.api.unfollowArtist(id);
  }
}

function toLibraryItem(artist: ArtistSummaryDto): LibraryItem {
  return {
    id: artist.id,
    title: artist.name,
    kind: 'artist',
    cover: imageUrl(artist.avatar?.imageId, '') || undefined,
    link: ['/artist', artist.id],
  };
}
