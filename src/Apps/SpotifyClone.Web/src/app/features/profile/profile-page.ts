import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { CdkMenu, CdkMenuItem } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { PLACEHOLDER_AVATAR } from '@core/api/media';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { LinkSharing } from '@core/share/link-sharing';
import { ProfileService } from '@data/services/profile.service';
import { CollectionLayout, CollectionMetaItem } from '@shared/ui/collection-layout/collection-layout';
import { ProfileDialogs } from '@shared/ui/dialogs/profile-dialogs';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { PageState } from '@shared/ui/page-state/page-state';
import { TrackTable } from '@shared/ui/track-table/track-table';

/** A user and their public playlists. On their own page they also see what they've played the most. */
@Component({
  selector: 'app-profile-page',
  imports: [CdkMenu, CdkMenuItem, FaIconComponent, CollectionLayout, MediaShelf, PageState, TrackTable],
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
  protected readonly dialogs = inject(ProfileDialogs);
  protected readonly links = inject(LinkSharing);

  protected readonly profile = apiResource({
    params: () => this.id(),
    stream: ({ params }) => this.profiles.getProfile(params),
  });

  protected readonly isOwn = computed(() => this.auth.user()?.id === this.id());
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
    const count = this.profile.hasValue() ? this.profile.value().playlistCount : 0;
    return count ? [{ text: `${count} public ${count === 1 ? 'playlist' : 'playlists'}` }] : [];
  });
}
