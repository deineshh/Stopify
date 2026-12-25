import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AuthStore } from '@core/auth/auth.store';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { InstallApp } from '@core/install/install-app';
import { SkinId } from '@core/appearance/skins';
import { WhatsNew } from '@data/services/whats-new.service';

/**
 * Avatar button with the account menu (Profile, What's New, Friend Activity, Settings, Install app,
 * Skin, Theme, Log out).
 */
@Component({
  selector: 'app-user-menu',
  imports: [RouterLink, FaIconComponent],
  templateUrl: './user-menu.html',
  styleUrl: './user-menu.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:pointerdown)': 'onDocumentPointerDown($event)',
    '(keydown.escape)': 'close(true)',
    '[class.align-start]': "align() === 'start'",
    '[class.open-up]': 'openUp()',
  },
})
export class UserMenu {
  /** Which edge of the avatar the menu lines up with: `start` opens it to the right. */
  readonly align = input<'start' | 'end'>('end');
  /** Opens above the avatar (an avatar at the bottom of the screen). */
  readonly openUp = input(false);
  protected readonly auth = inject(AuthStore);
  protected readonly appearance = inject(AppearanceStore);
  protected readonly installApp = inject(InstallApp);
  protected readonly whatsNew = inject(WhatsNew);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');

  protected readonly open = signal(false);
  protected readonly loggingOut = signal(false);
  /** The Skin or Theme list opened inside the menu. */
  protected readonly section = signal<'skin' | 'theme' | null>(null);

  protected toggle(): void {
    this.open.update((open) => !open);
    this.section.set(null);
  }

  protected install(): void {
    this.close();
    this.installApp.install();
  }

  protected toggleSection(section: 'skin' | 'theme'): void {
    this.section.update((open) => (open === section ? null : section));
  }

  protected chooseSkin(id: SkinId): void {
    this.close();
    this.appearance.setSkin(id);
  }

  protected chooseTheme(id: string): void {
    this.appearance.setTheme(id);
  }

  close(restoreFocus = false): void {
    if (!this.open()) {
      return;
    }
    this.open.set(false);
    if (restoreFocus) {
      this.trigger().nativeElement.focus();
    }
  }

  protected logOut(): void {
    this.loggingOut.set(true);
    this.auth.logout().subscribe(() => {
      this.loggingOut.set(false);
      this.close();
      void this.router.navigateByUrl('/');
    });
  }

  protected onDocumentPointerDown(event: PointerEvent): void {
    if (!this.host.nativeElement.contains(event.target as Node)) {
      this.close();
    }
  }
}
