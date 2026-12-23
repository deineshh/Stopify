import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AuthStore } from '@core/auth/auth.store';
import { LayoutStore } from '@core/layout/layout.store';
import { SearchQuery } from '@core/layout/search-query';
import { ViewportService } from '@core/layout/viewport.service';
import { UserMenu } from '@layout/global-header/user-menu/user-menu';
import { YoutuneLogo } from './youtune-logo';

/**
 * YouTune's top bar: menu button and logo over the guide, the search field, and the account.
 * On phones: logo, a search button and the account.
 */
@Component({
  selector: 'app-youtune-top-bar',
  imports: [RouterLink, FaIconComponent, UserMenu, YoutuneLogo],
  templateUrl: './youtune-top-bar.html',
  styleUrl: './youtune-top-bar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'banner', '[class.scrolled]': 'layout.mainScrollTop() > 0' },
})
export class YoutuneTopBar {
  protected readonly auth = inject(AuthStore);
  protected readonly layout = inject(LayoutStore);
  protected readonly search = inject(SearchQuery);
  protected readonly viewport = inject(ViewportService);
}
