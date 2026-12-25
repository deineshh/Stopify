import { ChangeDetectionStrategy, Component, DOCUMENT, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { finalize, switchMap, tap } from 'rxjs';
import { ApiError, toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { ToastService } from '@core/notifications/toast.service';
import { BillingApi } from '@data/api/billing-api';
import { ConfirmDialogs } from '@shared/ui/dialogs/confirm-dialogs';

/** What Premium has to offer, and the way to get it or to cancel it. */
@Component({
  selector: 'app-premium-page',
  imports: [DatePipe, FaIconComponent],
  templateUrl: './premium-page.html',
  styleUrl: './premium-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PremiumPage {
  protected readonly auth = inject(AuthStore);
  private readonly billing = inject(BillingApi);
  private readonly confirm = inject(ConfirmDialogs);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly location = inject(DOCUMENT).location;

  protected readonly benefits = [
    'Download albums and playlists, and listen without a connection',
    'Better sound: up to 192 kbit/s instead of 128',
  ];

  protected readonly subscription = apiResource({
    params: () => (this.auth.isPremium() ? this.auth.user()?.id : undefined),
    stream: () => this.billing.subscription(),
  });
  protected readonly busy = signal(false);

  protected subscribe(): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { redirect: '/premium' } });
      return;
    }
    this.busy.set(true);
    this.billing.checkout().subscribe({
      next: (url) => this.location.assign(url),
      error: (error: unknown) => {
        this.busy.set(false);
        const apiError = toApiError(error);
        this.toast.show(
          apiError.has('Subscription.AlreadyActivated')
            ? 'You have Premium already. It can take a minute to show here.'
            : failureMessage(apiError, "Premium isn't available right now. Try again later."),
        );
      },
    });
  }

  protected cancel(): void {
    this.confirm
      .ask({
        title: 'Cancel Premium?',
        message: 'You keep it until the end of the time you have paid for.',
        confirmLabel: 'Cancel Premium',
      })
      .pipe(
        tap(() => this.busy.set(true)),
        switchMap(() => this.billing.cancel()),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: () => {
          this.subscription.reload();
          this.toast.show('Premium was cancelled.');
        },
        error: (error: unknown) => this.toast.show(failureMessage(toApiError(error), "Couldn't cancel Premium. Try again.")),
      });
  }
}

function failureMessage(error: ApiError, fallback: string): string {
  return error.isNetworkError ? "Couldn't reach Stopify. Check your connection." : fallback;
}
