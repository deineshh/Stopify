import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthStore } from '@core/auth/auth.store';
import { LayoutStore } from '@core/layout/layout.store';
import { MainView } from '@core/layout/main-view';
import { ViewportService } from '@core/layout/viewport.service';
import { ToastOutlet } from '@shared/ui/toast/toast';
import { FullScreenPlayer } from '@layout/full-screen-player/full-screen-player';
import { UserMenu } from '@layout/global-header/user-menu/user-menu';
import { MobileNav, MobileNavTab } from '@layout/mobile-nav/mobile-nav';
import { NowPlayingBar } from '@layout/now-playing-bar/now-playing-bar';
import { LyricsPanel } from '@layout/lyrics-panel/lyrics-panel';
import { QueuePanel } from '@layout/queue-panel/queue-panel';
import { OfflineBar } from '@layout/offline-bar/offline-bar';
import { RemoteBar } from '@layout/remote-bar/remote-bar';
import { setUpShell } from '@layout/player-integration/shell';
import { AppelLogo } from './appel-logo';
import { AppelPlayer } from './appel-player';
import { AppelSidebar } from './appel-sidebar';

/**
 * Appel Music's layout (Apple Music style). Desktop: sidebar, the page, a floating player pill
 * over the bottom of it, and "Playing Next" (Stopify's queue panel) or the lyrics as a drawer on
 * the right.
 * Phones: a top bar with the account, the page, and Stopify's mini player and tabs as floating
 * pills (skin stylesheet).
 */
@Component({
  selector: 'app-appel-layout',
  imports: [
    RouterLink,
    RouterOutlet,
    MainView,
    ToastOutlet,
    FullScreenPlayer,
    UserMenu,
    MobileNav,
    NowPlayingBar,
    LyricsPanel,
    QueuePanel,
    OfflineBar,
    RemoteBar,
    AppelLogo,
    AppelPlayer,
    AppelSidebar,
  ],
  templateUrl: './appel-layout.html',
  styleUrl: './appel-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown)': 'shortcuts.handle($event)' },
})
export class AppelLayout {
  protected readonly shortcuts = setUpShell();
  protected readonly auth = inject(AuthStore);
  protected readonly layout = inject(LayoutStore);
  protected readonly viewport = inject(ViewportService);

  /** What the drawer shows. Stopify's Now Playing and Friend Activity views aren't part of this skin. */
  protected readonly drawer = computed(() => {
    const panel = this.layout.rightPanel();
    return (panel === 'queue' || panel === 'lyrics') && !this.viewport.isMobile() ? panel : null;
  });

  protected readonly tabs: readonly MobileNavTab[] = [
    { label: 'Home', icon: 'house', link: '/', exact: true },
    { label: 'Search', icon: 'magnifying-glass', link: '/search', exact: false },
    { label: 'Library', icon: 'list-ul', link: '/collection', exact: false },
  ];
}
