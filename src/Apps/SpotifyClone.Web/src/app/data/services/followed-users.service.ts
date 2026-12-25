import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { fetchAllPages } from '@core/api/pagination';
import { LibraryApi } from '../api/library-api';
import { LibraryEntries } from './library-entries';

/** The people the signed-in user follows (the Follow buttons on profiles). Only their ids: Your Library doesn't show them. */
@Injectable({ providedIn: 'root' })
export class FollowedUsers extends LibraryEntries<{ id: string }> {
  private readonly api = inject(LibraryApi);

  protected override readonly messages = {
    added: "You're following them now.",
    removed: "You don't follow them any more.",
    failed: "Couldn't change who you follow. Try again.",
  };

  protected override load(userId: string): Observable<{ id: string }[]> {
    return fetchAllPages((page) => this.api.followedUsers(userId, page)).pipe(
      map((followed) => followed.map(({ user }) => ({ id: user.id }))),
    );
  }

  protected override add(id: string): Observable<void> {
    return this.api.followUser(id);
  }

  protected override remove(id: string): Observable<void> {
    return this.api.unfollowUser(id);
  }
}
