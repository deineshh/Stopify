import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CdkMenu, CdkMenuItem, CdkMenuItemRadio, CdkMenuTrigger } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { PLACEHOLDER_AVATAR } from '@core/api/media';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { ToastService } from '@core/notifications/toast.service';
import { LinkSharing } from '@core/share/link-sharing';
import { USER_ROLES, UserRole } from '@data/models/profile.models';
import { FollowedUsers } from '@data/services/followed-users.service';
import { ProfileService } from '@data/services/profile.service';
import { CollectionLayout, CollectionMetaItem } from '@shared/ui/collection-layout/collection-layout';
import { ProfileDialogs } from '@shared/ui/dialogs/profile-dialogs';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { SubmenuTrigger } from '@shared/ui/menus/submenu-trigger';
import { PageState } from '@shared/ui/page-state/page-state';
import { TrackTable } from '@shared/ui/track-table/track-table';

const ROLE_LABELS: Record<UserRole, string> = { listener: 'Listener', creator: 'Creator', admin: 'Admin' };

/**
 * A user and their public playlists. On their own page they also see what they've played the most;
 * on everyone else's, admins choose what the user may do.
 */
@Component({
  selector: 'app-profile-page',
  imports: [
    CdkMenu,
    CdkMenuItem,
    CdkMenuItemRadio,
    CdkMenuTrigger,
    FaIconComponent,
    CollectionLayout,
    MediaShelf,
    PageState,
    SubmenuTrigger,
    TrackTable,
  ],
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'profile-page' },
})
export class ProfilePage {
  /** Bound from the `:id` route parameter. */
  readonly id = input.required<string>();

  private readonly profiles = inject(ProfileService);
  private readonly auth = inject(AuthStore);
  private readonly toast = inject(ToastService);
  protected readonly followedUsers = inject(FollowedUsers);
  protected readonly dialogs = inject(ProfileDialogs);
  protected readonly links = inject(LinkSharing);

  protected readonly profile = apiResource({
    params: () => this.id(),
    stream: ({ params }) => this.profiles.getProfile(params),
  });

  protected readonly isOwn = computed(() => this.auth.user()?.id === this.id());

  protected readonly roles = USER_ROLES;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly role = computed(() => (this.profile.hasValue() ? this.profile.value().role : null));
  protected readonly canChangeRole = computed(() => this.auth.user()?.role === 'admin' && !this.isOwn());

  private readonly top = apiResource({
    params: () => (this.isOwn() ? this.id() : undefined),
    stream: () => this.profiles.getTopItems(),
  });
  protected readonly topItems = computed(() => (this.isOwn() && this.top.hasValue() ? this.top.value() : null));

  /** The user's own name and photo come from the session, so a change shows at once. */
  protected readonly name = computed(() =>
    this.isOwn() ? this.auth.user()!.displayName : this.profile.hasValue() ? this.profile.value().name : '',
  );
  protected readonly avatar = computed(() =>
    this.isOwn()
      ? (this.auth.avatar() ?? PLACEHOLDER_AVATAR)
      : this.profile.hasValue()
        ? this.profile.value().avatar
        : PLACEHOLDER_AVATAR,
  );

  protected readonly meta = computed<CollectionMetaItem[]>(() => {
    if (!this.profile.hasValue()) {
      return [];
    }
    const { playlistCount, followerCount, followingCount } = this.profile.value();
    return [
      ...(playlistCount ? [{ text: `${playlistCount} public ${playlistCount === 1 ? 'playlist' : 'playlists'}` }] : []),
      ...(followerCount ? [{ text: `${followerCount} ${followerCount === 1 ? 'follower' : 'followers'}` }] : []),
      ...(followingCount ? [{ text: `${followingCount} following` }] : []),
    ];
  });

  constructor() {
    // The user is one of the followers now, or isn't any more.
    this.followedUsers.changed.pipe(takeUntilDestroyed()).subscribe(() => this.profile.reload());
  }

  protected changeRole(role: UserRole): void {
    if (role === this.role()) {
      return;
    }
    const name = this.name();
    this.profiles.changeRole(this.id(), role).subscribe({
      next: () => {
        this.profile.update((profile) => profile && { ...profile, role });
        this.toast.show(`${name} is ${role === 'admin' ? 'an' : 'a'} ${role} now.`);
      },
      error: () => this.toast.show(`Couldn't change the role of ${name}. Try again.`),
    });
  }
}
