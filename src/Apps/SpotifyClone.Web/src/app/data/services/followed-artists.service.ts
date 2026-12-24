import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { fetchAllPages } from '@core/api/pagination';
import { LibraryApi } from '../api/library-api';
import { FollowedArtistDto } from '../api/library.dtos';
import { LibraryItem } from '../models/library.models';
import { LibraryEntries } from './library-entries';

/** The artists the signed-in user follows (the Follow buttons). */
@Injectable({ providedIn: 'root' })
export class FollowedArtists extends LibraryEntries {
  private readonly api = inject(LibraryApi);

  protected override load(): Observable<LibraryItem[]> {
    return fetchAllPages((page) => this.api.followedArtists(page)).pipe(
      map((followed) => followed.map(toLibraryItem)),
    );
  }

  protected override add(id: string): Observable<void> {
    return this.api.followArtist(id);
  }

  protected override remove(id: string): Observable<void> {
    return this.api.unfollowArtist(id);
  }
}

function toLibraryItem({ artist, followedAtUtc }: FollowedArtistDto): LibraryItem {
  return {
    id: artist.id,
    title: artist.name,
    kind: 'artist',
    cover: imageUrl(artist.avatar?.imageId, '') || undefined,
    addedAt: Date.parse(followedAtUtc),
    link: ['/artist', artist.id],
  };
}
