import { PLATFORM_ID, REQUEST, runInInjectionContext, EnvironmentInjector } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AppearanceStore, skinIs } from './appearance.store';

describe('AppearanceStore', () => {
  const html = () => document.documentElement;

  function setup(providers: unknown[] = []): AppearanceStore {
    TestBed.configureTestingModule({ providers: [provideRouter([]), ...(providers as never[])] });
    return TestBed.inject(AppearanceStore);
  }

  // Before and after: the choice lives in localStorage, a cookie and <html>, which other test
  // files running in the same worker would otherwise inherit.
  function reset(): void {
    localStorage.clear();
    document.cookie = 'stopify-appearance=; Path=/; Max-Age=0';
    html().removeAttribute('data-skin');
    html().removeAttribute('data-theme');
    document.head.querySelectorAll('link[data-skin-stylesheet]').forEach((link) => link.remove());
  }

  beforeEach(reset);
  afterEach(reset);

  it('starts on Stopify Dark and puts it on <html>', () => {
    const store = setup();
    expect(store.skin().id).toBe('stopify');
    expect(store.theme().id).toBe('stopify-dark');
    expect(html().dataset['skin']).toBe('stopify');
    expect(html().dataset['theme']).toBe('stopify-dark');
  });

  it("switches skin with that skin's default theme, saves it and reloads the route", () => {
    const store = setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    store.setSkin('appel');

    expect(store.theme().id).toBe('appel-light');
    expect(html().dataset['skin']).toBe('appel');
    expect(html().dataset['theme']).toBe('appel-light');
    expect(JSON.parse(localStorage.getItem('stopify.appearance')!)).toEqual({ skin: 'appel', themes: {} });
    expect(document.cookie).toContain('stopify-appearance=appel%3Aappel-light');
    expect(navigate).toHaveBeenCalledWith('/', { onSameUrlNavigation: 'reload' });
  });

  it("links only the active skin's own stylesheet", () => {
    const store = setup();
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const links = () => [...document.head.querySelectorAll('link[data-skin-stylesheet]')].map((l) => l.getAttribute('href'));

    expect(links()).toEqual([]);
    store.setSkin('youtune');
    expect(links()).toEqual(['skin-youtune.css']);
    store.setSkin('appel');
    expect(links()).toEqual(['skin-appel.css']);
    store.setSkin('stopify');
    expect(links()).toEqual([]);
  });

  it('remembers the last theme of each skin', () => {
    const store = setup();
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    store.setSkin('appel');
    store.setTheme('appel-dark');
    store.setSkin('stopify');
    expect(store.theme().id).toBe('stopify-dark');
    store.setSkin('appel');

    expect(store.theme().id).toBe('appel-dark');
    expect(html().dataset['theme']).toBe('appel-dark');
  });

  it("ignores a theme that isn't the current skin's", () => {
    const store = setup();
    store.setTheme('appel-dark');
    expect(store.theme().id).toBe('stopify-dark');
  });

  it('restores the saved choice', () => {
    localStorage.setItem('stopify.appearance', JSON.stringify({ skin: 'appel', themes: { appel: 'appel-dark' } }));
    const store = setup();
    expect(store.skin().id).toBe('appel');
    expect(store.theme().id).toBe('appel-dark');
  });

  it('falls back to Stopify for an unknown saved skin', () => {
    localStorage.setItem('stopify.appearance', JSON.stringify({ skin: 'winamp', themes: {} }));
    expect(setup().skin().id).toBe('stopify');
  });

  it('reads the cookie when rendering on the server', () => {
    const store = setup([
      { provide: PLATFORM_ID, useValue: 'server' },
      {
        provide: REQUEST,
        useValue: new Request('http://localhost/', { headers: { cookie: 'a=1; stopify-appearance=youtune%3Ayoutune-dark' } }),
      },
    ]);
    expect(store.skin().id).toBe('youtune');
    expect(html().dataset['theme']).toBe('youtune-dark');
  });

  it("links the skin's stylesheet with only the DOM calls the server's DOM has", () => {
    // Domino (the server's DOM) has no ParentNode.append() or ChildNode.remove(): a non-default
    // skin used to crash every server render with "document.head.append is not a function".
    const head = document.head as unknown as Record<string, unknown>;
    head['append'] = undefined;
    try {
      const store = setup([
        { provide: PLATFORM_ID, useValue: 'server' },
        { provide: REQUEST, useValue: new Request('http://localhost/', { headers: { cookie: 'stopify-appearance=appel%3Aappel-dark' } }) },
      ]);
      expect(store.skin().id).toBe('appel');
      expect(document.head.querySelector('link[data-skin-stylesheet]')?.getAttribute('href')).toBe('skin-appel.css');
    } finally {
      delete head['append'];
    }
  });

  it('keeps another window (the miniplayer) in step until it is detached', () => {
    const store = setup();
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const other = document.implementation.createHTMLDocument('miniplayer');

    store.attach(other);
    expect(other.documentElement.dataset['skin']).toBe('stopify');
    store.setSkin('youtune');
    expect(other.documentElement.dataset['skin']).toBe('youtune');

    store.detach(other);
    store.setSkin('appel');
    expect(other.documentElement.dataset['skin']).toBe('youtune');
  });

  it('matches a skin route only while that skin is active', () => {
    const store = setup();
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const matches = () =>
      runInInjectionContext(TestBed.inject(EnvironmentInjector), () => skinIs('youtune')({}, []));

    expect(matches()).toBe(false);
    store.setSkin('youtune');
    expect(matches()).toBe(true);
  });
});
