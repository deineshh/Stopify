import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LayoutStore } from '@core/layout/layout.store';
import { FriendActivityList } from '@shared/ui/friend-activity/friend-activity';

/** Right sidebar "Friend Activity" view. */
@Component({
  selector: 'app-friends-panel',
  imports: [FaIconComponent, FriendActivityList],
  template: `
    <header class="friends-view__header">
      <h1 class="friends-view__title">Friend Activity</h1>
      <button class="friends-view__close-btn" type="button" title="Close" (click)="layout.closeRightPanel()">
        <fa-icon [icon]="['fas', 'xmark']" />
      </button>
    </header>
    <app-friend-activity class="friends-view__main" />
  `,
  styleUrl: './friends-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FriendsPanel {
  protected readonly layout = inject(LayoutStore);
}
