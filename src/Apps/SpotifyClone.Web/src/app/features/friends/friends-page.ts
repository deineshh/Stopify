import { ChangeDetectionStrategy, Component } from '@angular/core';
import { FriendActivityList } from '@shared/ui/friend-activity/friend-activity';

/** Friend Activity as a page: on phones, and in the skins without a panel for it. */
@Component({
  selector: 'app-friends-page',
  imports: [FriendActivityList],
  template: `
    <h1 class="friends-page__title">Friend Activity</h1>
    <app-friend-activity />
  `,
  styles: `
    :host {
      box-sizing: border-box;
      display: block;
      margin: 0 auto;
      max-width: 640px;
      padding: 32px 16px;
    }

    .friends-page__title {
      font-size: 2rem;
      font-weight: bold;
      margin: 0 8px 20px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FriendsPage {}
