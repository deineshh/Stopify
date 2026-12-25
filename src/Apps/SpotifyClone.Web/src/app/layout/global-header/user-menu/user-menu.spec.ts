import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { UserMenu } from './user-menu';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { InstallApp } from '@core/install/install-app';
import { provideTestDefaults } from '../../../testing/test-providers';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { TEST_USER } from '../../../testing/auth.fixtures';

describe('UserMenu', () => {
  // The appearance is saved per device: start every test on the default skin.
  beforeEach(() => {
    localStorage.clear();
    document.cookie = 'stopify-appearance=; Path=/; Max-Age=0';
  });

  function setup() {
    const auth = mockAuthStore('authenticated');
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(UserMenu);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const trigger = el.querySelector<HTMLButtonElement>('.global-header__user-widget--btn')!;
    return { fixture, el, trigger, auth: auth.mock, navigate };
  }

  it("shows the user's initial and opens the menu", () => {
    const { fixture, el, trigger } = setup();
    expect(trigger.textContent?.trim()).toBe('A');
    expect(trigger.getAttribute('aria-expanded')).toBe('false');

    trigger.click();
    fixture.detectChanges();
    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    // Profile, What's New, Friend Activity, Settings, Skin, Theme, Log out.
    expect(el.querySelectorAll('[role="menuitem"]').length).toBe(7);
    expect([...el.querySelectorAll('a[role="menuitem"]')].map((a) => a.getAttribute('href'))).toEqual([
      '/user/u1',
      '/whats-new',
      '/friends',
      '/settings',
    ]);
  });

  it("shows the user's photo when they have one", () => {
    const { fixture, trigger, auth } = setup();
    auth.signIn({ ...TEST_USER, avatar: { imageId: 'me', width: 300, height: 300 } });
    fixture.detectChanges();
    expect(trigger.querySelector('img')?.getAttribute('src')).toBe('/images/me/image.webp');
  });

  it('installs the app where the browser can', () => {
    const { fixture, el, trigger } = setup();
    const installApp = TestBed.inject(InstallApp);
    installApp.watch();
    const prompt = vi.fn().mockResolvedValue(undefined);
    window.dispatchEvent(Object.assign(new Event('beforeinstallprompt'), { prompt }));
    trigger.click();
    fixture.detectChanges();

    const item = [...el.querySelectorAll<HTMLButtonElement>('[role="menuitem"]')].find((b) => b.textContent === 'Install app');
    item!.click();
    fixture.detectChanges();
    expect(prompt).toHaveBeenCalled();
    expect(el.querySelector('[role="menu"]')).toBeNull();
  });

  it('switches skin and theme from their lists', () => {
    const { fixture, el, trigger, navigate } = setup();
    const appearance = TestBed.inject(AppearanceStore);
    const item = (label: string) =>
      [...el.querySelectorAll<HTMLButtonElement>('[role="menuitem"], [role="menuitemradio"]')].find((b) =>
        b.textContent?.trim().startsWith(label),
      )!;

    trigger.click();
    fixture.detectChanges();
    expect(item('Skin').textContent).toContain('Stopify');
    item('Skin').click();
    fixture.detectChanges();
    expect(item('Skin').getAttribute('aria-expanded')).toBe('true');
    const options = el.querySelectorAll('[role="menuitemradio"]');
    expect([...options].map((o) => o.textContent?.trim())).toEqual(['Stopify', 'YouTune Music', 'Appel Music']);
    expect(options[0].getAttribute('aria-checked')).toBe('true');

    item('Appel Music').click();
    fixture.detectChanges();
    expect(appearance.skin().id).toBe('appel');
    expect(navigate).toHaveBeenCalledWith('/', { onSameUrlNavigation: 'reload' });
    expect(el.querySelector('[role="menu"]')).toBeNull();

    trigger.click();
    fixture.detectChanges();
    item('Theme').click();
    fixture.detectChanges();
    item('Dark').click();
    fixture.detectChanges();
    expect(appearance.theme().id).toBe('appel-dark');
    expect(item('Theme').textContent).toContain('Dark');
    appearance.setSkin('stopify');
  });

  it('closes on Escape and on outside clicks', () => {
    const { fixture, el, trigger } = setup();
    trigger.click();
    fixture.detectChanges();
    el.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(el.querySelector('[role="menu"]')).toBeNull();
    expect(document.activeElement).toBe(trigger);

    trigger.click();
    fixture.detectChanges();
    document.body.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true }));
    fixture.detectChanges();
    expect(el.querySelector('[role="menu"]')).toBeNull();
  });

  it('logs out and goes home', () => {
    const { fixture, el, trigger, auth, navigate } = setup();
    trigger.click();
    fixture.detectChanges();
    [...el.querySelectorAll<HTMLButtonElement>('button[role="menuitem"]')].find((b) => b.textContent?.includes('Log out'))!.click();
    expect(auth.logout).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/');
  });
});
