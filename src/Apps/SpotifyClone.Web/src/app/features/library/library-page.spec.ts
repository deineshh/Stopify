import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { LibraryService } from '@data/services/library.service';
import { LibraryPage } from './library-page';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { flushAnyLibrary } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('LibraryPage', () => {
  async function open(url: string) {
    TestBed.configureTestingModule({
      providers: [
        ...provideTestDefaults(),
        mockAuthStore('authenticated').provider,
        provideRouter([{ path: 'collection', component: LibraryPage }], withComponentInputBinding()),
      ],
    });
    const harness = await RouterTestingHarness.create();
    const settle = async () => {
      const http = TestBed.inject(HttpTestingController);
      flushAnyLibrary(http);
      http.match('/api/v1/me/playback').forEach((req) => req.flush(null));
      await harness.fixture.whenStable();
      harness.detectChanges();
    };
    const go = async (next: string) => {
      await harness.navigateByUrl(next);
      await settle();
    };
    await go(url);
    const chip = (label: string) =>
      [...harness.routeNativeElement!.querySelectorAll<HTMLButtonElement>('.left-sidebar__filter-btn')].find(
        (button) => button.textContent?.trim() === label,
      )!;
    return { go, settle, chip, library: TestBed.inject(LibraryService), router: TestBed.inject(Router) };
  }

  it('opens on the kind in the address', async () => {
    const { go, chip, library } = await open('/collection?filter=albums');
    expect(library.filter()).toBe('albums');
    expect(chip('Albums').getAttribute('aria-pressed')).toBe('true');

    await go('/collection?filter=artists');
    expect(library.filter()).toBe('artists');
    await go('/collection');
    expect(library.filter()).toBeNull();
  });

  it('keeps the picked chip in the address', async () => {
    const { settle, chip, library, router } = await open('/collection?filter=albums');
    chip('Playlists').click();
    await settle();
    expect(router.url).toBe('/collection?filter=playlists');
    chip('Playlists').click();
    await settle();
    expect(router.url).toBe('/collection');
    expect(library.filter()).toBeNull();
  });

  it('ignores a filter it does not know', async () => {
    const { library } = await open('/collection?filter=podcasts');
    expect(library.filter()).toBeNull();
  });
});
