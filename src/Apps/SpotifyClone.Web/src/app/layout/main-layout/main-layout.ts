import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { LayoutStore } from '@core/layout/layout.store';
import { MainView } from '@core/layout/main-view';
import { ViewportService } from '@core/layout/viewport.service';
import { GlobalHeader } from '../global-header/global-header';
import { LibrarySidebar } from '../library-sidebar/library-sidebar';
import { NowPlayingPanel } from '../now-playing-panel/now-playing-panel';
import { QueuePanel } from '../queue-panel/queue-panel';
import { FriendsPanel } from '../friends-panel/friends-panel';
import { LyricsPanel } from '../lyrics-panel/lyrics-panel';
import { NowPlayingBar } from '../now-playing-bar/now-playing-bar';
import { MainFooter } from '../main-footer/main-footer';
import { MobileNav } from '../mobile-nav/mobile-nav';
import { ToastOutlet } from '@shared/ui/toast/toast';
import { OfflineBar } from '../offline-bar/offline-bar';
import { RemoteBar } from '../remote-bar/remote-bar';
import { ResizeHandle } from '../resize-handle/resize-handle';
import { FullScreenPlayer } from '../full-screen-player/full-screen-player';
import { setUpShell } from '../player-integration/shell';

/**
 * Stopify's application shell (also the fallback for skins without a layout of their own):
 * header, library, main view, right sidebar and player bar on desktop; main view, mini player
 * and tab bar on phones.
 */
@Component({
  selector: 'app-main-layout',
  imports: [
    RouterOutlet,
    MainView,
    GlobalHeader,
    LibrarySidebar,
    NowPlayingPanel,
    QueuePanel,
    FriendsPanel,
    LyricsPanel,
    NowPlayingBar,
    RemoteBar,
    MainFooter,
    MobileNav,
    OfflineBar,
    ResizeHandle,
    ToastOutlet,
    FullScreenPlayer,
  ],
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown)': 'shortcuts.handle($event)' },
})
export class MainLayout {
  protected readonly shortcuts = setUpShell();
  protected readonly layout = inject(LayoutStore);
  protected readonly viewport = inject(ViewportService);
}
