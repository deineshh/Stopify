import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { HttpTestingController } from '@angular/common/http/testing';
import { UploadPage } from './upload-page';
import { ImportDraft } from '@data/services/import-draft.service';
import { provideTestDefaults } from '../../testing/test-providers';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { fakeHub } from '../../testing/hub.fake';
import { OWN_ARTIST, readyPreview } from '../../testing/ingestion.fixtures';

describe('UploadPage', () => {
  function setup() {
    const auth = mockAuthStore('authenticated', { ...TEST_USER, role: 'creator' });
    const hub = fakeHub();
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider, hub.provider] });
    const http = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(UploadPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url === '/api/v1/genres').flush([{ id: 'g1', name: 'Pop', coverImageId: null }]);
    http.expectOne((req) => req.url === '/api/v1/moods').flush([{ id: 'm1', name: 'Chill', coverImageId: null }]);
    const draft = fixture.debugElement.injector.get(ImportDraft);
    const tagAll = () =>
      draft.updateSongs(
        draft.songs().map((song) => song.externalId),
        { genreIds: ['g1'], moodIds: ['m1'] },
      );
    const el = fixture.nativeElement as HTMLElement;
    const render = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const type = (text: string) => {
      const textarea = el.querySelector<HTMLTextAreaElement>('#upload-links')!;
      textarea.value = text;
      textarea.dispatchEvent(new Event('input'));
    };
    const submit = () => el.querySelector<HTMLFormElement>('.upload-page__form')!.dispatchEvent(new Event('submit'));
    return { el, http, render, type, submit, navigate, hub, tagAll };
  }

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it("refuses links that aren't YouTube", async () => {
    const { el, render, type, submit } = setup();
    type('https://youtu.be/v1\nhttps://vimeo.com/123');
    submit();
    await render();
    expect(el.querySelector('.upload-page__error')?.textContent).toContain('https://vimeo.com/123');
  });

  it('reads the links, then shows the songs and what is left to choose', async () => {
    const { el, http, render, type, submit, hub } = setup();
    type('https://youtu.be/v1\n\n  https://youtu.be/v2  ');
    submit();

    const start = http.expectOne('/api/v1/imports/previews');
    expect(start.request.body).toEqual({ urls: ['https://youtu.be/v1', 'https://youtu.be/v2'] });
    start.flush({ previewId: 'preview-1' });
    await render();

    http.expectOne('/api/v1/imports/previews/preview-1').flush(readyPreview({ status: 'reading', items: [] }));
    await render();
    expect(el.querySelector('.upload-page__reading')).toBeTruthy();

    hub.latest()!.emit('ImportPreviewUpdated', 'preview-1');
    http.expectOne('/api/v1/imports/previews/preview-1').flush(readyPreview());
    await render();

    expect(el.querySelectorAll('.import-songs__row').length).toBe(2);
    expect(el.querySelector('.import-albums__title-input')).toBeTruthy();
    expect(el.querySelector('.upload-page__creates')?.textContent).toContain('New albums: Aquarium');
    expect(el.querySelector('.upload-page__save-status')?.textContent).toContain('2 things left to fix');
  });

  it('saves and opens the upload', async () => {
    const { el, http, render, type, submit, navigate, tagAll } = setup();
    type('https://www.youtube.com/playlist?list=PL1');
    submit();
    http.expectOne('/api/v1/imports/previews').flush({ previewId: 'preview-1' });
    await render();
    http.expectOne('/api/v1/imports/previews/preview-1').flush(readyPreview());
    await render();
    tagAll();
    await render();
    expect(el.querySelector('.upload-page__save-status')?.textContent).toContain('Ready to upload 2 songs');

    el.querySelector<HTMLButtonElement>('.upload-page__save-btn')!.click();
    const save = http.expectOne((req) => req.method === 'POST' && req.url === '/api/v1/imports');
    expect(save.request.body.albums[0]).toMatchObject({ title: 'Aquarium', newMainArtistKeys: ['artist-1'] });
    expect(save.request.body.items[0]).toMatchObject({ genreIds: ['g1'], moodIds: ['m1'] });
    save.flush({ batchId: 'batch-1' });
    expect(navigate).toHaveBeenCalledWith(['/uploads', 'batch-1']);
  });

  it('lists what is missing when Save is clicked too early', async () => {
    const { el, http, render, type, submit } = setup();
    type('https://youtu.be/v1');
    submit();
    http.expectOne('/api/v1/imports/previews').flush({ previewId: 'preview-1' });
    await render();
    http.expectOne('/api/v1/imports/previews/preview-1').flush(
      readyPreview({
        resolutions: {
          artists: [{ name: 'Aqua', match: 'close', candidates: [OWN_ARTIST] }],
          albums: [{ title: 'Aquarium', match: 'missing', candidates: [] }],
        },
      }),
    );
    await render();

    expect(el.querySelector('.lookup-chip')?.getAttribute('data-state')).toBe('unsure');
    el.querySelector<HTMLButtonElement>('.upload-page__save-btn')!.click();
    await render();
    const problems = el.querySelector('.upload-page__problems')?.textContent;
    expect(problems).toContain('2 songs need a genre.');
    expect(problems).toContain('Choose who "Aqua" is: an artist on Stopify or a new one.');
    // The empty genre and mood fields turn red.
    expect(el.querySelectorAll('app-tag-picker .lookup.is-invalid').length).toBe(4);
  });
});
