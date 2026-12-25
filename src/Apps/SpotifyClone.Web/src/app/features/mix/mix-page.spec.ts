import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { MixPage } from './mix-page';
import { resetAppearance } from '../../testing/appearance.fixtures';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { trackDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('MixPage', () => {
  beforeEach(resetAppearance);
  afterEach(resetAppearance);

  async function setup(mix: object | null) {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(MixPage);
    fixture.componentRef.setInput('id', 'm1');
    fixture.detectChanges();
    const request = http.expectOne('/api/v1/me/mixes/m1');
    if (mix) {
      request.flush({ id: 'm1', number: 1, ...mix });
    } else {
      request.flush(null, { status: 404, statusText: 'Not Found' });
    }
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    flushAnyLibrary(http);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return { fixture, el, title: () => el.querySelector('h1')?.textContent?.trim() };
  }

  it('shows the songs, named the way the skin names the mix', async () => {
    const { fixture, el, title } = await setup({
      type: 'Daily',
      number: 2,
      tracks: [trackDto('t1', 'a1', { albumId: null }), trackDto('t2', 'a1', { albumId: null })],
    });

    expect(title()).toBe('Daily Mix 2');
    expect(el.querySelector('app-cover-label')?.textContent).toBe('Daily Mix 2');
    expect(el.querySelector('.playlist-page__info-section--header-text')?.textContent).toBe(`Made for ${TEST_USER.displayName}`);
    expect(el.querySelector('.playlist-page__info-section--description')?.textContent).toBe('DESH and more. New songs every day.');
    expect(el.querySelector('.playlist-page__info-section--meta-text')?.textContent).toBe('2 songs, 6 min 0 sec');
    expect(el.querySelectorAll('.track-table__track').length).toBe(2);

    TestBed.inject(AppearanceStore).setSkin('youtune');
    fixture.detectChanges();
    expect(title()).toBe('My Mix 2');
  });

  it('has no number when there is only one of its kind', async () => {
    const { title } = await setup({ type: 'Discover', tracks: [] });
    expect(title()).toBe('Discover Mix');
  });

  it('says so when there is no such mix', async () => {
    const { el } = await setup(null);
    expect(el.textContent).toContain("Couldn't find that mix");
  });
});
