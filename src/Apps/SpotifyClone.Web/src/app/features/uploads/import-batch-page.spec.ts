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
    details.items[1] = {
      ...details.items[1],
      status: 'failed',
      failureReason: 'The video is private.',
      failureStage: 'download',
      failureErrors: [
        { code: 'AudioSource.Private', message: 'The video is private.' },
        { code: 'YtDlp.Output', message: '[youtube] v2: Private video. Sign in if you\'ve been granted access' },
      ],
      attempts: 1,
    };
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();

    expect(el.querySelector('.uploads__item-reason')?.textContent).toContain('The video is private.');
    expect(el.querySelector('.uploads__failed-bar')?.textContent).toContain('1 song failed.');
    el.querySelector<HTMLButtonElement>('.uploads__item .uploads__secondary-btn')!.click();
    http.expectOne('/api/v1/imports/batch-1/items/item-2/retry').flush(null);
    TestBed.tick();
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();

    el.querySelector<HTMLButtonElement>('.uploads__decision .uploads__primary-btn')!.click();
    http.expectOne('/api/v1/imports/batch-1/publish').flush(null);
    TestBed.tick();
    http.expectOne('/api/v1/imports/batch-1').flush({ ...details, status: 'running', publishAnywayRequested: true });
    await render();
    expect(el.querySelector('.uploads__decision')).toBeNull();
  });

  it('opens the details of a failed song: the step, what to do and the errors behind it', async () => {
    const { el, http, render } = setup();
    const details = batchDetails({ status: 'awaiting_publish' });
    details.items[0] = {
      ...details.items[0],
      status: 'failed',
      failureReason: 'Couldn\'t attach the audio to the song.',
      failureStage: 'audio_link',
      failureErrors: [{ code: 'Track.InvalidDuration', message: 'Duration must be greater that zero.' }],
      attempts: 0,
    };
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();

    const toggle = el.querySelector<HTMLButtonElement>('.uploads__item-reason .uploads__link-btn')!;
    expect(toggle.textContent).toContain('See details');
    expect(el.querySelector('.uploads__failure')).toBeNull();

    toggle.click();
    await render();
    const panel = el.querySelector('.uploads__failure')!;
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(panel.textContent).toContain('Attaching the audio to the song');
    expect(panel.textContent).toContain('Duration must be greater that zero.');
    expect(panel.querySelector('code')?.textContent).toBe('Track.InvalidDuration');
    // A first try doesn't show a count.
    expect(panel.textContent).not.toContain('Tries');

    el.querySelector<HTMLButtonElement>('.uploads__failed-bar .uploads__link-btn')!.click();
    await render();
    expect(el.querySelector('.uploads__failure')).toBeNull();
  });

  it('numbers songs from 1 within their album', async () => {
    const { el, http, render } = setup();
    const details = batchDetails();
    details.items = details.items.map((item, index) => ({ ...item, position: index }));
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();
    expect([...el.querySelectorAll('.uploads__item-position')].map((p) => p.textContent?.trim())).toEqual(['1', '2']);
  });

  it("says when Catalog refused to publish, shows why, and offers another try", async () => {
    const { el, http, render } = setup();
    // An earlier "publish anyway" already ran, and this upload came back to the decision.
    const details = { ...batchDetails({ status: 'awaiting_publish' }), publishAnywayRequested: true };
    details.items = details.items.map((item) => ({ ...item, status: 'ready' }));
    details.albums[0] = {
      ...details.albums[0],
      status: 'publish_failed',
      publishErrors: [{ code: 'Album.CannotPublish', message: 'Album is not ready to publish.' }],
    };
    http.expectOne('/api/v1/imports/batch-1').flush(details);
    await render();

    expect(el.querySelector('.uploads__decision p')?.textContent).toContain("couldn't publish the album");
    expect(el.querySelector('.uploads__decision button')?.textContent).toContain('Try publishing again');
    const albumError = el.querySelector('.uploads__failure--album')!;
    expect(albumError.textContent).toContain('Album is not ready to publish.');
    expect(albumError.querySelector('code')?.textContent).toBe('Album.CannotPublish');
    expect(el.querySelector('.uploads__album-status')?.textContent).toContain("Couldn't publish");
  });
});
