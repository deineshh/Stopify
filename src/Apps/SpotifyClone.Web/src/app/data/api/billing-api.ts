import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';

/** The user's Premium subscription (`GET /billing/me`). */
export interface SubscriptionDto {
  isPremium: boolean;
  /** Null for someone who never had one. */
  status: 'pending' | 'active' | 'pastdue' | 'canceled' | 'expired' | null;
  currentPeriodEnd: string | null;
  willCancelAtPeriodEnd: boolean | null;
}

/** Typed client for the Billing module. Stripe takes the payments, on pages of its own. */
@Injectable({ providedIn: 'root' })
export class BillingApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  subscription(): Observable<SubscriptionDto> {
    return this.http.get<SubscriptionDto>(this.url('/billing/me'));
  }

  /** The address of Stripe's page where the user pays. It sends them back to `/premium/success` or `/premium/cancel`. */
  checkout(): Observable<string> {
    return this.http
      .post<{ checkoutUrl: string }>(this.url('/billing/me/checkout'), null)
      .pipe(map((response) => response.checkoutUrl));
  }

  /** Premium stays until the end of the period that's paid for. */
  cancel(): Observable<void> {
    return this.http.post<void>(this.url('/billing/me/cancel'), null);
  }
}
