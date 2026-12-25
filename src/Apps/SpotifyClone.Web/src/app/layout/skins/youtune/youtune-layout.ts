import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { NavigationStart, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { LayoutStore } from '@core/layout/layout.store';
import { MainView } from '@core/layout/main-view';
import { ViewportService } from '@core/layout/viewport.service';
import { ToastOutlet } from '@shared/ui/toast/toast';
import { FullScreenPlayer } from '@layout/full-screen-player/full-screen-player';
import { MobileNav, MobileNavTab } from '@layout/mobile-nav/mobile-nav';
import { NowPlayingBar } from '@layout/now-playing-bar/now-playing-bar';
import { OfflineBar } from '@layout/offline-bar/offline-bar';
import { RemoteBar } from '@layout/remote-bar/remote-bar';
import { setUpShell } from '@layout/player-integration/shell';
import { YoutuneGuide } from './youtune-guide';
import { YoutunePlayerBar } from './youtune-player-bar';
import { YoutunePlayerPage } from './youtune-player-page';
import { YoutuneUpNextSheet } from './youtune-up-next-sheet';
import { YoutuneTopBar } from './youtune-top-bar';

/**
 * YouTune Music's layout (YouTube Music style). Desktop: top bar, guide, the page, and a
 * full-width player bar whose cover opens the player page over the content. Phones: top bar,
 * the page, Stopify's mini player and expanded player in YouTune's colors (skin stylesheet),
 * and YouTune's tabs.
 */
@Component({
  selector: 'app-youtune-layout',
  imports: [
    RouterOutlet,
    MainView,
    ToastOutlet,
    FullScreenPlayer,
    MobileNav,
    NowPlayingBar,
    OfflineBar,
    RemoteBar,
    YoutuneGuide,
    YoutunePlayerBar,
    YoutunePlayerPage,
    YoutuneUpNextSheet,
    YoutuneTopBar,
  ],
  templateUrl: './youtune-layout.html',
  styleUrl: './youtune-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown)': 'shortcuts.handle($event)',
    '(keydown.escape)': 'playerPage.set(false)',
  },
})
export class YoutuneLayout {
  protected readonly shortcuts = setUpShell();
  protected readonly layout = inject(LayoutStore);
  protected readonly viewport = inject(ViewportService);

  /** The player page is open over the content (desktop). */
  protected readonly playerPage = signal(false);

  protected readonly tabs: readonly MobileNavTab[] = [
    { label: 'Home', icon: 'house', link: '/', exact: true },
    { label: 'Explore', icon: 'compass', link: '/search', exact: false },
    { label: 'Library', icon: 'bookmark', link: '/collection', exact: false },
  ];

  constructor() {
    // Going somewhere else (a link in the bar, the guide) shows that page, not the player.
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationStart),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(() => this.playerPage.set(false));
  }
}
