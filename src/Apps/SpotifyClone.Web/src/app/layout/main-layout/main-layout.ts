import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  viewChild,
} from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { LayoutStore } from '@core/layout/layout.store';
import { ViewportService } from '@core/layout/viewport.service';
import { GlobalHeader } from '../global-header/global-header';
import { LibrarySidebar } from '../library-sidebar/library-sidebar';
import { NowPlayingPanel } from '../now-playing-panel/now-playing-panel';
import { QueuePanel } from '../queue-panel/queue-panel';
import { NowPlayingBar } from '../now-playing-bar/now-playing-bar';
import { MainFooter } from '../main-footer/main-footer';
import { MobileNav } from '../mobile-nav/mobile-nav';
import { ToastOutlet } from '@shared/ui/toast/toast';
import { ResizeHandle } from '../resize-handle/resize-handle';
import { FullScreenPlayer } from '../full-screen-player/full-screen-player';
import { Dialog } from '@angular/cdk/dialog';
import { PlayerShortcuts } from '../player-integration/player-shortcuts';
import { MediaSessionSync } from '../player-integration/media-session';

/**
 * Application shell: header, library, main view, right sidebar and player bar
 * on desktop; main view, mini player and tab bar on phones.
 */
@Component({
  selector: 'app-main-layout',
  imports: [
    RouterOutlet,
    GlobalHeader,
    LibrarySidebar,
    NowPlayingPanel,
    QueuePanel,
    NowPlayingBar,
    MainFooter,
    MobileNav,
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
  protected readonly shortcuts = inject(PlayerShortcuts);
  private readonly dialog = inject(Dialog);
  protected readonly layout = inject(LayoutStore);
  protected readonly viewport = inject(ViewportService);

  private readonly mainView = viewChild.required<ElementRef<HTMLElement>>('mainView');

  constructor() {
    inject(MediaSessionSync).start();
    this.shortcuts.showHelp = () => void this.openShortcuts();

    // Every navigation starts at the top of the main view (it is the scroll container, not the window).
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(() => {
        this.mainView().nativeElement.scrollTop = 0;
        this.layout.setMainScrollTop(0);
      });
  }

  /** Ctrl + / : loaded on first use; a second press closes it. */
  private async openShortcuts(): Promise<void> {
    const { ShortcutsDialog } = await import('../player-integration/shortcuts-dialog');
    const open = this.dialog.openDialogs.find((ref) => ref.componentInstance instanceof ShortcutsDialog);
    if (open) {
      open.close();
      return;
    }
    if (this.dialog.openDialogs.length === 0) {
      this.dialog.open(ShortcutsDialog, {
        backdropClass: 'dialog-backdrop',
        panelClass: 'dialog-panel',
        ariaLabelledBy: 'shortcuts-dialog-title',
      });
    }
  }

  protected onMainScroll(event: Event): void {
    this.layout.setMainScrollTop((event.target as HTMLElement).scrollTop);
  }
}
