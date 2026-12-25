import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { Page, PageRequest, pageParams, toPage } from '@core/api/pagination';
import { AlbumSummaryDto } from './catalog.dtos';
import {
  FollowedArtistDto,
  FollowedUserActivityDto,
  FollowedUserDto,
  SavedAlbumDto,
  SavedPlaylistDto,
} from './library.dtos';

/**
 * Typed client for the Library module (`/me/albums`, `/me/playlists/saved`, `/me/following`).
 * The lists start with the last one added. Adding something twice or removing something that isn't
 * there succeeds.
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

  savedPlaylists(page: PageRequest = {}): Observable<Page<SavedPlaylistDto>> {
    return this.list<SavedPlaylistDto>('/me/playlists/saved', page);
  }

  savePlaylist(playlistId: string): Observable<void> {
    return this.http.put<void>(this.url(`/me/playlists/saved/${encodeURIComponent(playlistId)}`), null);
  }

  removePlaylist(playlistId: string): Observable<void> {
    return this.http.delete<void>(this.url(`/me/playlists/saved/${encodeURIComponent(playlistId)}`));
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

  /** What the followed artists have released in the last 90 days, the newest first. */
  newReleases(page: PageRequest = {}): Observable<Page<AlbumSummaryDto>> {
    return this.list<AlbumSummaryDto>('/me/following/artists/releases', page);
  }

  /** Who somebody follows. Everyone can see that. */
  followedUsers(userId: string, page: PageRequest = {}): Observable<Page<FollowedUserDto>> {
    return this.list<FollowedUserDto>(`/users/${encodeURIComponent(userId)}/following`, page);
  }

  followers(userId: string, page: PageRequest = {}): Observable<Page<FollowedUserDto>> {
    return this.list<FollowedUserDto>(`/users/${encodeURIComponent(userId)}/followers`, page);
  }

  /** Only of those who share it, who is listening first. */
  followedUsersActivity(): Observable<FollowedUserActivityDto[]> {
    return this.http.get<FollowedUserActivityDto[]>(this.url('/me/following/users/activity'));
  }

  followUser(userId: string): Observable<void> {
    return this.http.put<void>(this.url(`/me/following/users/${encodeURIComponent(userId)}`), null);
  }

  unfollowUser(userId: string): Observable<void> {
    return this.http.delete<void>(this.url(`/me/following/users/${encodeURIComponent(userId)}`));
  }

  private list<T>(path: string, page: PageRequest): Observable<Page<T>> {
    return this.http
      .get<T[]>(this.url(path), { params: pageParams(page), observe: 'response' })
      .pipe(map((response) => toPage(response.body, response.headers, page)));
  }
}
