import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EMPTY, catchError, exhaustMap, take, takeWhile, timer } from 'rxjs';
import { AuthStore } from '@core/auth/auth.store';

/** Stripe tells the API about the payment on its own, usually within seconds. */
const CHECK_INTERVAL_MS = 3000;
const CHECKS = 20;

/** Where Stripe sends the user back to. A new access token says when they have Premium. */
@Component({
  selector: 'app-premium-success-page',
  imports: [RouterLink],
  template: `
    <section class="premium-page__hero" role="status">
      @if (auth.isPremium()) {
        <h1 class="premium-page__title">Welcome to Premium</h1>
        <p class="premium-page__note">Everything is ready.</p>
      } @else if (late()) {
        <h1 class="premium-page__title">Thank you</h1>
        <p class="premium-page__note">Your Premium is on its way. It can take a few more minutes to show here.</p>
      } @else {
        <h1 class="premium-page__title">Thank you</h1>
        <p class="premium-page__note">Getting your Premium ready…</p>
      }
      <a class="premium-page__btn premium-page__home" routerLink="/">Start listening</a>
    </section>
  `,
  styleUrl: './premium-page.scss',
  styles: `
    .premium-page__home {
      display: inline-block;
      margin-top: 28px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PremiumSuccessPage {
  protected readonly auth = inject(AuthStore);
  protected readonly late = signal(false);

  constructor() {
    timer(0, CHECK_INTERVAL_MS)
      .pipe(
        take(CHECKS),
        takeWhile(() => !this.auth.isPremium()),
        exhaustMap(() => this.auth.refresh().pipe(catchError(() => EMPTY))),
        takeUntilDestroyed(),
      )
      .subscribe({ complete: () => this.late.set(!this.auth.isPremium()) });
  }
}
