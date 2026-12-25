import {
  ChangeDetectionStrategy,
  Component,
  DOCUMENT,
  DestroyRef,
  PLATFORM_ID,
  computed,
  inject,
  signal,
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { FriendActivityService } from '@data/services/friend-activity.service';
import { FollowedUsers } from '@data/services/followed-users.service';
import { PlayerService } from '@data/services/player.service';
import { ArtistNamesPipe } from '../../pipes/artist-names.pipe';
import { TimeAgoPipe } from '../../pipes/time-ago.pipe';

const REFRESH_MS = 30_000;

/** The people the user follows, and what they listen to right now or played last. Stays up to date. */
@Component({
  selector: 'app-friend-activity',
  imports: [RouterLink, FaIconComponent, ArtistNamesPipe, TimeAgoPipe],
  templateUrl: './friend-activity.html',
  styleUrl: './friend-activity.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FriendActivityList {
  private readonly service = inject(FriendActivityService);
  private readonly followedUsers = inject(FollowedUsers);
  protected readonly auth = inject(AuthStore);
  protected readonly player = inject(PlayerService);

  protected readonly friends = apiResource({
    params: () => this.auth.user()?.id,
    stream: () => this.service.getActivity(),
  });
  protected readonly now = signal(Date.now());

  protected readonly followsNobody = computed(
    () => !this.followedUsers.isLoading() && !this.followedUsers.items().length,
  );

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) {
      return;
    }
    const document = inject(DOCUMENT);
    const refresh = () => {
      if (!document.hidden) {
        this.now.set(Date.now());
        this.friends.reload();
      }
    };
    const timer = setInterval(refresh, REFRESH_MS);
    document.addEventListener('visibilitychange', refresh);
    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
      document.removeEventListener('visibilitychange', refresh);
    });
  }
}
