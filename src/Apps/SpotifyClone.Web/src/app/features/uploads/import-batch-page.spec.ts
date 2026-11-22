import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ImportBatchPage } from './import-batch-page';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { fakeHub } from '../../testing/hub.fake';
import { batchDetails } from '../../testing/ingestion.fixtures';

describe('ImportBatchPage', () => {
  function setup() {
    const auth = mockAuthStore('authenticated', { ...TEST_USER, role: 'creator' });
    const hub = fakeHub();
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider, hub.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ImportBatchPage);
    fixture.componentRef.setInput('id', 'batch-1');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const render = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { el, http, render, hub };
  }

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('shows each song with its status and the overall progress', async () => {
    const { el, http, render } = setup();
    http.expectOne('/api/v1/imports/batch-1').flush(batchDetails());
    await render();

    const statuses = [...el.querySelectorAll('.uploads__item-status')].map((s) => s.textContent?.trim());
    expect(statuses).toEqual(['Ready', 'Converting']);
    expect(el.querySelector('.uploads__progress')?.getAttribute('aria-valuenow')).toBe('50');
    expect(el.querySelector('.uploads__secondary-btn')?.textContent).toContain('Cancel upload');
  });

  it('reloads when the hub says this upload moved on', async () => {
    const { el, http, render, hub } = setup();
    http.expectOne('/api/v1/imports/batch-1').flush(batchDetails());
    await render();
    await new Promise((resolve) => setTimeout(resolve));

    hub.latest()!.emit('ImportBatchUpdated', 'someone-else');
    hub.latest()!.emit('ImportBatchUpdated', 'batch-1');
    TestBed.tick();
    http.expectOne('/api/v1/imports/batch-1').flush(batchDetails({ status: 'completed' }));
    await render();
    expect(el.querySelector('.uploads__status')?.textContent).toContain('Done');
  });

  it('retries failed songs and publishes anyway', async () => {
    const { el, http, render } = setup();
    const details = batchDetails({ status: 'awaiting_publish' });
    details.albums[0].status = 'left_unpublished';
    details.items[1] = { ...details.items[1], status: 'failed', failureReason: 'Video unavailable' };
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();

    expect(el.querySelector('.uploads__item-reason')?.textContent).toContain('Video unavailable');
    el.querySelector<HTMLButtonElement>('.uploads__item .uploads__secondary-btn')!.click();
    http.expectOne('/api/v1/imports/batch-1/items/item-2/retry').flush(null);
    TestBed.tick();
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();

    el.querySelector<HTMLButtonElement>('.uploads__decision .uploads__primary-btn')!.click();
    http.expectOne('/api/v1/imports/batch-1/publish').flush(null);
    TestBed.tick();
    http.expectOne('/api/v1/imports/batch-1').flush({ ...details, publishAnywayRequested: true });
    await render();
    expect(el.querySelector('.uploads__decision')).toBeNull();
  });
});
