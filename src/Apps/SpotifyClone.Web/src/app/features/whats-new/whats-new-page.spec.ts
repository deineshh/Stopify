import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { WhatsNew } from '@data/services/whats-new.service';
import { WhatsNewPage } from './whats-new-page';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { albumSummaryDto, artistDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary, flushLibraryEntries } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('WhatsNewPage', () => {
  beforeEach(() => localStorage.clear());

  async function setup(releases: string[], { artists = [artistDto('desh')] as object[], seen = [] as string[] } = {}) {
    localStorage.setItem('stopify.whats-new.u1', JSON.stringify(seen));
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('authenticated').provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(WhatsNewPage);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('app-page-state')).toBeTruthy();
    flushLibraryEntries(http, artists);
    http.expectOne((req) => req.url === '/api/v1/me/following/artists/releases').flush(releases.map((id) => albumSummaryDto(id)));
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    flushAnyLibrary(http); // The cards' menus.
    await fixture.whenStable();
    fixture.detectChanges();
    const text = (selector: string) => [...el.querySelectorAll(selector)].map((item) => item.textContent?.trim());
    return { fixture, el, text };
  }

  it('shows what is new on top, and marks it as seen', async () => {
    const { el, text } = await setup(['a3', 'a2', 'a1'], { seen: ['a1'] });
    expect(text('.track-group__header-group--title-text')).toEqual(['New', 'Earlier']);
    expect(text('.track-item__title-text')).toEqual(['Album a3', 'Album a2', 'Album a1']);
    // It's a page of its own: nothing is hidden behind "Show all".
    expect(el.querySelector('.track-group__header-group--show-all-anchor')).toBeNull();
    expect(el.querySelectorAll('.track-items.expanded').length).toBe(2);
    expect(TestBed.inject(WhatsNew).unseen()).toEqual([]);
    expect(JSON.parse(localStorage.getItem('stopify.whats-new.u1')!)).toEqual(['a3', 'a2', 'a1']);
  });

  it('says what will show up here when there is nothing', async () => {
    expect((await setup([])).text('.whats-new-page__empty-title')).toEqual(['Nothing new right now']);
    TestBed.resetTestingModule();
    expect((await setup([], { artists: [] })).text('.whats-new-page__empty-title')).toEqual(["You don't follow any artists yet"]);
  });
});
