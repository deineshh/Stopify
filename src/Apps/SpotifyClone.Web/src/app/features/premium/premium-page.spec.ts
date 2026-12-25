import { ApplicationRef, DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { ToastService } from '@core/notifications/toast.service';
import { PremiumPage } from './premium-page';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { provideTestDefaults } from '../../testing/test-providers';

describe('PremiumPage', () => {
  afterEach(() => {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  /** The page can't be left in tests. */
  const assign = vi.fn();
  /** The real document, except for its location. */
  const leavingDocument = () =>
    new Proxy(document, {
      get: (target, property) => {
        const value = property === 'location' ? { assign } : Reflect.get(target, property, target);
        return typeof value === 'function' ? value.bind(target) : value;
      },
    });

  function setup(status: 'anonymous' | 'authenticated', premium = false) {
    const auth = mockAuthStore(status);
    auth.mock.isPremium.set(premium);
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PremiumPage);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const settle = async () => {
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.inject(ApplicationRef).tick();
      fixture.detectChanges();
    };
    return { http, el, settle, button: () => el.querySelector<HTMLButtonElement>('.premium-page__btn') };
  }

  it('asks guests to log in first', () => {
    const { http, button } = setup('anonymous');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    button()!.click();
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { redirect: '/premium' } });
    http.verify();
  });

  it("opens Stripe's page", () => {
    TestBed.overrideComponent(PremiumPage, { add: { providers: [{ provide: DOCUMENT, useFactory: leavingDocument }] } });
    const { http, button } = setup('authenticated');
    button()!.click();
    http.expectOne('/api/v1/billing/me/checkout').flush({ checkoutUrl: 'https://checkout.stripe.test/1' });
    expect(assign).toHaveBeenCalledWith('https://checkout.stripe.test/1');
  });

  it("says so when it can't", async () => {
    const { http, settle, button } = setup('authenticated');
    button()!.click();
    http.expectOne('/api/v1/billing/me/checkout').flush(null, { status: 500, statusText: 'Error' });
    await settle();
    expect(TestBed.inject(ToastService).current()?.text).toBe("Premium isn't available right now. Try again later.");
    expect(button()!.disabled).toBe(false);
  });

  it('says until when it runs, and cancels it once confirmed', async () => {
    const { http, el, settle, button } = setup('authenticated', true);
    const details = { isPremium: true, status: 'active', currentPeriodEnd: '2027-01-24T12:00:00Z', willCancelAtPeriodEnd: false };
    http.expectOne('/api/v1/billing/me').flush(details);
    await settle();
    expect(button()).toBeNull();
    expect(el.textContent).toContain('It renews on January 24, 2027.');

    el.querySelector<HTMLButtonElement>('.premium-page__link')!.click();
    await settle();
    document.querySelector<HTMLButtonElement>('[role="alertdialog"] .dialog__btn--danger')!.click();
    http.expectOne('/api/v1/billing/me/cancel').flush(null);
    await settle();
    http.expectOne('/api/v1/billing/me').flush({ ...details, status: 'canceled', willCancelAtPeriodEnd: true });
    await settle();
    expect(el.textContent).toContain('It ends on January 24, 2027.');
    expect(el.querySelector('.premium-page__link')).toBeNull();
  });
});
