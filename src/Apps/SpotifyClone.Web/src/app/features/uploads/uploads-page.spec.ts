import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { UploadsPage } from './uploads-page';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';

describe('UploadsPage', () => {
  function setup() {
    const auth = mockAuthStore('authenticated', { ...TEST_USER, role: 'creator' });
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(UploadsPage);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const render = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { el, http, render };
  }

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('lists uploads with their progress and links to each one', async () => {
    const { el, http, render } = setup();
    http.expectOne((req) => req.url === '/api/v1/imports').flush([
      {
        id: 'b1',
        status: 'awaiting_publish',
        createdAtUtc: '2026-11-22T10:00:00Z',
        completedAtUtc: null,
        songCount: 3,
        readyCount: 2,
        failedCount: 1,
        albumTitles: ['Aquarium'],
      },
    ]);
    await render();

    const batch = el.querySelector('.uploads__batch')!;
    expect(batch.getAttribute('href')).toBe('/uploads/b1');
    expect(batch.textContent).toContain('Aquarium');
    expect(batch.textContent).toContain('2 of 3 songs ready');
    expect(batch.textContent).toContain('1 failed');
    expect(batch.querySelector('.uploads__status')?.textContent).toContain('Needs your decision');
  });

  it('invites a first upload when there are none', async () => {
    const { el, http, render } = setup();
    http.expectOne((req) => req.url === '/api/v1/imports').flush([]);
    await render();
    expect(el.querySelector('.uploads__empty')?.textContent).toContain('Nothing uploaded yet');
    expect(el.querySelector('.uploads__primary-btn')?.getAttribute('href')).toBe('/upload');
  });
});
