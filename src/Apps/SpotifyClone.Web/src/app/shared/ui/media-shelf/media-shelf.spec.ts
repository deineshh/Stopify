import { TestBed } from '@angular/core/testing';
import { MediaShelf } from './media-shelf';
import { MediaShelf as MediaShelfModel } from '@data/models/catalog.models';
import { provideTestDefaults } from '../../../testing/test-providers';

describe('MediaShelf', () => {
  const shelf: MediaShelfModel = {
    id: 'discography',
    eyebrow: 'Made For',
    title: 'Discography',
    filters: [{ label: 'All' }, { label: 'Singles and EPs', kinds: ['single', 'ep'] }],
    items: [
      { id: 'a', kind: 'album', title: 'A', cover: '/a.jpg', shape: 'rounded' },
      { id: 'b', kind: 'ep', title: 'B', cover: '/b.jpg', shape: 'rounded' },
    ],
  };

  function setup(extra: Partial<MediaShelfModel> = {}) {
    TestBed.configureTestingModule({ providers: provideTestDefaults() });
    const fixture = TestBed.createComponent(MediaShelf);
    fixture.componentRef.setInput('shelf', { ...shelf, ...extra });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const showAll = () => el.querySelector<HTMLElement>('.track-group__header-group--show-all-anchor')!;
    return { fixture, el, showAll };
  }

  it('renders the header and every card, and narrows them down with its filters', () => {
    const { fixture, el } = setup();
    expect(el.querySelector('h2')?.textContent).toContain('Discography');
    expect(el.querySelector('.track-group__header-group--title-top-text')?.textContent).toContain('Made For');
    expect(el.querySelectorAll('app-media-card').length).toBe(2);

    const chips = el.querySelectorAll<HTMLButtonElement>('.track-group__filter-group button');
    expect(chips[0].classList).toContain('active');
    chips[1].click();
    fixture.detectChanges();
    expect(chips[0].classList).not.toContain('active');
    expect(chips[1].getAttribute('aria-pressed')).toBe('true');
    const cards = el.querySelectorAll('app-media-card');
    expect(cards.length).toBe(1);
    expect(cards[0].textContent).toContain('B');
  });

  it('opens up the row with "Show all"', () => {
    const { fixture, el, showAll } = setup();
    expect(showAll().textContent?.trim()).toBe('Show all');
    showAll().click();
    fixture.detectChanges();
    expect(el.querySelector('.track-items')?.classList).toContain('expanded');
    expect(showAll().getAttribute('aria-expanded')).toBe('true');
    expect(showAll().textContent?.trim()).toBe('Show less');

    // Another shelf starts as one row again.
    fixture.componentRef.setInput('shelf', { ...shelf, title: 'Something else' });
    fixture.detectChanges();
    expect(el.querySelector('.track-items')?.classList).not.toContain('expanded');
  });

  it('links to a page with more instead, if there is one', () => {
    const { showAll } = setup({ more: { label: 'See discography', link: ['/artist', 'desh'] } });
    expect(showAll().getAttribute('href')).toBe('/artist/desh');
    expect(showAll().textContent?.trim()).toBe('See discography');
  });
});
