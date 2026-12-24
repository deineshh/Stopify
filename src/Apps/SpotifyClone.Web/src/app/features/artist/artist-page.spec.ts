import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { HttpTestingController } from '@angular/common/http/testing';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { ArtistPage } from './artist-page';
import { resetAppearance } from '../../testing/appearance.fixtures';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { artistDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary, flushLibraryEntries } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('ArtistPage', () => {
  beforeEach(resetAppearance);
  afterEach(resetAppearance);

  async function setup(status: 'anonymous' | 'authenticated', followed: object[] = []) {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore(status).provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ArtistPage);
    fixture.componentRef.setInput('id', 'desh');
    fixture.detectChanges();
    http.expectOne('/api/v1/artists/desh').flush({ ...artistDto('desh', 'DESH'), bio: null, banner: null, gallery: [] });
    http.expectOne((req) => req.url === '/api/v1/artists/desh/top-tracks').flush([]);
    http.expectOne((req) => req.url === '/api/v1/albums').flush([]);
    http.match('/api/v1/me/playback').forEach((req) => req.flush(null));
    flushLibraryEntries(http, followed);
    flushAnyLibrary(http);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const follow = el.querySelector<HTMLButtonElement>('.playlist-page__main-section--follow-btn')!;
    return { fixture, http, follow };
  }

  it('follows the artist', async () => {
    const { fixture, http, follow } = await setup('authenticated');
    expect(follow.textContent?.trim()).toBe('Follow');
    follow.click();
    fixture.detectChanges();
    expect(follow.textContent?.trim()).toBe('Following');
    expect(follow.getAttribute('aria-pressed')).toBe('true');
    http.expectOne((req) => req.method === 'PUT' && req.url === '/api/v1/me/following/artists/desh').flush(null);
  });

  it('sends guests to log in and keeps the button as it was', async () => {
    const { fixture, follow } = await setup('anonymous');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    follow.click();
    fixture.detectChanges();
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.anything());
    expect(follow.textContent?.trim()).toBe('Follow');
  });

  it('uses the words of the skin', async () => {
    const { fixture, follow } = await setup('authenticated', [artistDto('desh', 'DESH')]);
    expect(follow.textContent?.trim()).toBe('Following');
    TestBed.inject(AppearanceStore).setSkin('youtune');
    fixture.detectChanges();
    expect(follow.textContent?.trim()).toBe('Subscribed');
  });
});
