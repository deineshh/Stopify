import { ApplicationRef } from '@angular/core';
import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { throwError } from 'rxjs';
import { ApiError } from '@core/api/api-error';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { ToastService } from '@core/notifications/toast.service';
import { Downloads } from '@data/services/downloads/downloads.service';
import { SettingsPage } from './settings-page';
import { resetAppearance } from '../../testing/appearance.fixtures';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { fakeDownloads } from '../../testing/downloads.fakes';
import { provideTestDefaults } from '../../testing/test-providers';

describe('SettingsPage', () => {
  beforeEach(resetAppearance);
  afterEach(() => {
    resetAppearance();
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  function setup() {
    const auth = mockAuthStore('authenticated');
    TestBed.configureTestingModule({
      providers: [...provideTestDefaults(), auth.provider, ...fakeDownloads().providers],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(SettingsPage);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const button = (label: string) =>
      [...el.querySelectorAll<HTMLButtonElement>('button')].find((item) => item.textContent?.trim() === label)!;
    return { fixture, el, auth: auth.mock, navigate, button };
  }

  const confirm = (selector: string) => {
    TestBed.inject(ApplicationRef).tick();
    document.querySelector<HTMLButtonElement>(`[role="alertdialog"] ${selector}`)!.click();
  };

  it('shows the account and its plan', () => {
    const { fixture, el, auth } = setup();
    expect(el.textContent).toContain('Aqua Studios');
    expect(el.textContent).toContain('aqua@studios.com');
    expect(el.textContent).toContain('Free');
    auth.isPremium.set(true);
    fixture.detectChanges();
    expect(el.textContent).toContain('Premium');
  });

  it('shares what the user listens to only when they say so', () => {
    const { fixture, el, auth } = setup();
    const http = TestBed.inject(HttpTestingController);
    const toast = vi.spyOn(TestBed.inject(ToastService), 'show');
    const sharing = [...el.querySelectorAll<HTMLButtonElement>('[role="switch"]')].find((item) =>
      item.textContent?.includes('Share what I listen to'),
    )!;
    const toggle = () => {
      sharing.click();
      fixture.detectChanges();
      return http.expectOne('/api/v1/users/u1/privacy');
    };
    expect(sharing.getAttribute('aria-checked')).toBe('false');

    const failing = toggle();
    expect(failing.request.body).toEqual({ sharesListeningActivity: true });
    expect(sharing.getAttribute('aria-checked')).toBe('true');
    expect(sharing.disabled).toBe(true);
    failing.flush(null, { status: 500, statusText: 'Error' });
    fixture.detectChanges();
    expect(sharing.getAttribute('aria-checked')).toBe('false');
    expect(toast).toHaveBeenLastCalledWith("Couldn't save that. Try again.");

    toggle().flush(null);
    auth.signIn({ ...TEST_USER, sharesListeningActivity: true });
    fixture.detectChanges();
    expect(sharing.getAttribute('aria-checked')).toBe('true');
    expect(sharing.disabled).toBe(false);
  });

  it('changes the skin and the theme', () => {
    const { fixture, button } = setup();
    const appearance = TestBed.inject(AppearanceStore);
    expect(button('Stopify').getAttribute('aria-pressed')).toBe('true');
    button('Appel Music').click();
    fixture.detectChanges();
    expect(appearance.skin().id).toBe('appel');
    button('Dark').click();
    fixture.detectChanges();
    expect(appearance.theme().id).toBe('appel-dark');
    expect(button('Dark').getAttribute('aria-pressed')).toBe('true');
  });

  it('has the downloads of Premium users', () => {
    const { fixture, el, auth, button } = setup();
    expect(el.querySelector('#settings-downloads')).toBeNull();
    auth.isPremium.set(true);
    fixture.detectChanges();
    expect(el.textContent).toContain('0 songs, 0 KB');
    expect(button('Remove all').disabled).toBe(true);

    button('Normal').click();
    fixture.detectChanges();
    expect(button('Normal').getAttribute('aria-pressed')).toBe('true');
    expect(TestBed.inject(Downloads).quality()).toBe('normal');
  });

  it('logs out here', () => {
    const { auth, navigate, button } = setup();
    button('Log out').click();
    expect(auth.logout).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('logs out everywhere once confirmed', () => {
    const { auth, button } = setup();
    button('Log out everywhere').click();
    confirm('.dialog__btn--secondary');
    expect(auth.logoutEverywhere).not.toHaveBeenCalled();

    button('Log out everywhere').click();
    confirm('.dialog__btn--danger');
    expect(auth.logoutEverywhere).toHaveBeenCalled();
  });

  it('says so when logging out everywhere fails', () => {
    const { fixture, auth, button } = setup();
    auth.logoutEverywhere.mockReturnValue(throwError(() => new ApiError(500, 'Error', 'Error')));
    button('Log out everywhere').click();
    confirm('.dialog__btn--danger');
    fixture.detectChanges();
    expect(TestBed.inject(ToastService).current()?.text).toBe("Couldn't log out everywhere. Try again.");
    expect(button('Log out everywhere').disabled).toBe(false);
  });
});
