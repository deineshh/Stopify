import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { Page, PageRequest, pageParams, toPage } from '@core/api/pagination';
import { FollowedArtistDto, SavedAlbumDto } from './library.dtos';

/**
 * Typed client for the Library module (`/me/albums`, `/me/following/artists`). Both lists start
 * with the last one added. Adding something twice or removing something that isn't there succeeds.
 */
@Injectable({ providedIn: 'root' })
export class LibraryApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  savedAlbums(page: PageRequest = {}): Observable<Page<SavedAlbumDto>> {
    return this.list<SavedAlbumDto>('/me/albums', page);
  }

  saveAlbum(albumId: string): Observable<void> {
    return this.http.put<void>(this.url(`/me/albums/${encodeURIComponent(albumId)}`), null);
  }

  removeAlbum(albumId: string): Observable<void> {
    return this.http.delete<void>(this.url(`/me/albums/${encodeURIComponent(albumId)}`));
  }

  followedArtists(page: PageRequest = {}): Observable<Page<FollowedArtistDto>> {
    return this.list<FollowedArtistDto>('/me/following/artists', page);
  }

  followArtist(artistId: string): Observable<void> {
    return this.http.put<void>(this.url(`/me/following/artists/${encodeURIComponent(artistId)}`), null);
  }

  unfollowArtist(artistId: string): Observable<void> {
    return this.http.delete<void>(this.url(`/me/following/artists/${encodeURIComponent(artistId)}`));
  }

  private list<T>(path: string, page: PageRequest): Observable<Page<T>> {
    return this.http
      .get<T[]>(this.url(path), { params: pageParams(page), observe: 'response' })
      .pipe(map((response) => toPage(response.body, response.headers, page)));
  }
}
