import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { GenreKind } from '@data/models/catalog.models';
import { GenrePage } from './genre-page';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { artistDto, trackDto } from '../../testing/catalog.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('GenrePage', () => {
  async function setup(kind: GenreKind, trackCount: number, cover: object | null = null) {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('anonymous').provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(GenrePage);
    fixture.componentRef.setInput('kind', kind);
    fixture.componentRef.setInput('id', 'x1');
    fixture.detectChanges();
    const tracks = Array.from({ length: trackCount }, (_, index) => ({ ...trackDto(`t${index + 1}`), albumId: null }));
    http.expectOne(`/api/v1/${kind}s/x1`).flush({ id: 'x1', name: 'Energetic', cover });
    http.expectOne((req) => req.url === `/api/v1/${kind}s/x1/top-tracks`).flush(tracks);
    http.expectOne((req) => req.url === '/api/v1/artists').flush(trackCount ? [artistDto('desh', 'DESH')] : []);
    http.expectOne((req) => req.url === '/api/v1/albums').flush([]);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return { fixture, el, rows: () => el.querySelectorAll('.track-table__track').length };
  }

  it('shows the songs and who makes them, and no cover when there is none', async () => {
    const { el, rows } = await setup('mood', 3);
    expect(el.querySelector('h1')?.textContent?.trim()).toBe('Energetic');
    expect(el.querySelector('.playlist-page__info-section--header-text')?.textContent).toBe('Mood');
    expect(el.querySelector('.playlist-page__info-section--cover')).toBeNull();
    expect(rows()).toBe(3);
    expect(el.querySelector('.genre-page__more-btn')).toBeNull();
    expect([...el.querySelectorAll('app-media-shelf h2')].map((title) => title.textContent?.trim())).toEqual([
      'Popular artists',
    ]);
  });

  it('opens up a long list', async () => {
    const { fixture, el, rows } = await setup('genre', 14, { imageId: 'img' });
    expect(el.querySelector('.playlist-page__info-section--cover')?.getAttribute('src')).toBe('/images/img/image.webp');
    expect(rows()).toBe(10);
    const more = el.querySelector<HTMLButtonElement>('.genre-page__more-btn')!;
    more.click();
    fixture.detectChanges();
    expect(rows()).toBe(14);
    expect(more.textContent?.trim()).toBe('Show less');
  });

  it('says so when it has no songs', async () => {
    const { el } = await setup('genre', 0);
    expect(el.querySelector('.genre-page__empty')).toBeTruthy();
    expect(el.querySelector('app-media-shelf')).toBeNull();
  });
});
