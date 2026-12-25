import { ChangeDetectionStrategy, Component, inject, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { finalize, switchMap, tap } from 'rxjs';
import { ApiError, toApiError } from '@core/api/api-error';
import { PLACEHOLDER_AVATAR } from '@core/api/media';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { AuthStore } from '@core/auth/auth.store';
import { LogoutEverywhere } from '@core/auth/logout-everywhere';
import { InstallApp } from '@core/install/install-app';
import { ToastService } from '@core/notifications/toast.service';
import { DownloadStore } from '@data/services/downloads/download-store';
import { Downloads } from '@data/services/downloads/downloads.service';
import { ProfileService } from '@data/services/profile.service';
import { FileSizePipe } from '@shared/pipes/file-size.pipe';
import { AutoplayToggle } from '@shared/ui/autoplay-toggle/autoplay-toggle';
import { ConfirmDialogs } from '@shared/ui/dialogs/confirm-dialogs';
import { ProfileDialogs } from '@shared/ui/dialogs/profile-dialogs';
import { FilterChip } from '@shared/ui/filter-chip/filter-chip';
import { SwitchRow } from '@shared/ui/switch-row/switch-row';

/** The account, and how the app looks and plays on this device. */
@Component({
  selector: 'app-settings-page',
  imports: [RouterLink, AutoplayToggle, FileSizePipe, FilterChip, SwitchRow],
  templateUrl: './settings-page.html',
  styleUrl: './settings-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsPage {
  protected readonly auth = inject(AuthStore);
  protected readonly appearance = inject(AppearanceStore);
  protected readonly installApp = inject(InstallApp);
  protected readonly dialogs = inject(ProfileDialogs);
  protected readonly downloads = inject(Downloads);
  protected readonly store = inject(DownloadStore);
  private readonly profiles = inject(ProfileService);
  private readonly everywhere = inject(LogoutEverywhere);
  private readonly confirm = inject(ConfirmDialogs);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly noPhoto = PLACEHOLDER_AVATAR;
  protected readonly loggingOut = signal(false);

  /** Shows at once, and goes back if it can't be saved. */
  protected readonly sharing = linkedSignal(() => !!this.auth.user()?.sharesListeningActivity);
  protected readonly savingSharing = signal(false);

  protected toggleSharing(): void {
    const shares = !this.sharing();
    this.sharing.set(shares);
    this.savingSharing.set(true);
    this.profiles
      .shareListeningActivity(shares)
      .pipe(finalize(() => this.savingSharing.set(false)))
      .subscribe({
        error: (error: unknown) => {
          this.sharing.set(!shares);
          this.toast.show(
            toApiError(error).isNetworkError
              ? "Couldn't reach Stopify. Check your connection."
              : "Couldn't save that. Try again.",
          );
        },
      });
  }

  protected logOut(): void {
    this.loggingOut.set(true);
    this.auth.logout().subscribe(() => void this.router.navigateByUrl('/'));
  }

  protected removeDownloads(): void {
    this.confirm
      .ask({
        title: 'Remove all downloads?',
        message: "You won't be able to listen without a connection until you download something again.",
        confirmLabel: 'Remove all',
      })
      .subscribe(() => void this.downloads.removeAll());
  }

  protected logOutEverywhere(): void {
    this.confirm
      .ask({
        title: 'Log out everywhere?',
        message: 'You will have to log in again on every device, this one too. Music that plays stops.',
        confirmLabel: 'Log out',
      })
      .pipe(
        tap(() => this.loggingOut.set(true)),
        switchMap(() => this.everywhere.run()),
        finalize(() => this.loggingOut.set(false)),
      )
      .subscribe({
        error: (error: ApiError) =>
          this.toast.show(
            error.isNetworkError ? "Couldn't reach Stopify. Check your connection." : "Couldn't log out everywhere. Try again.",
          ),
      });
  }
}
