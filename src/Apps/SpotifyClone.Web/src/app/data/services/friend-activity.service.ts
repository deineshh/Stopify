import { Injectable, inject } from '@angular/core';
import { Observable, map, switchMap } from 'rxjs';
import { PLACEHOLDER_AVATAR, imageUrl } from '@core/api/media';
import { LibraryApi } from '../api/library-api';
import { FriendActivity } from '../models/profile.models';
import { TrackLookup } from './track-lookup.service';

/** What the people the user follows listen to, as far as they share it. */
@Injectable({ providedIn: 'root' })
export class FriendActivityService {
  private readonly api = inject(LibraryApi);
  private readonly lookup = inject(TrackLookup);

  /** Who is listening right now first, then the last ones who did. */
  getActivity(): Observable<FriendActivity[]> {
    return this.api.followedUsersActivity().pipe(
      switchMap((activities) =>
        this.lookup.tracks(activities.map(({ track }) => track)).pipe(
          map((tracks) =>
            activities.map(
              ({ user, playedAtUtc, isPlaying }, index): FriendActivity => ({
                id: user.id,
                name: user.displayName,
                avatar: imageUrl(user.avatar?.imageId, PLACEHOLDER_AVATAR),
                track: tracks[index],
                playedAt: Date.parse(playedAtUtc),
                playing: isPlaying,
              }),
            ),
          ),
        ),
      ),
    );
  }
}
