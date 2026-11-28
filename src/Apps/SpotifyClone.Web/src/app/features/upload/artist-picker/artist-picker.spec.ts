import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ArtistPicker } from './artist-picker';
import { ImportDraft } from '@data/services/import-draft.service';
import { provideTestDefaults } from '../../../testing/test-providers';
import { OTHER_ARTIST, OWN_ARTIST, readyPreview } from '../../../testing/ingestion.fixtures';

@Component({
  imports: [ArtistPicker],
  template: `<app-artist-picker label="Main artists" [role]="role()" [value]="value()" (valueChange)="value.set($event)" />`,
  providers: [ImportDraft],
})
class Host {
  readonly value = signal<string[]>([]);
  readonly role = signal<'main' | 'featured'>('main');
}

describe('ArtistPicker', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults()] });
    const fixture = TestBed.createComponent(Host);
    const draft = fixture.debugElement.injector.get(ImportDraft);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const field = el.querySelector<HTMLInputElement>('.lookup__input')!;
    const render = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const type = async (text: string) => {
      field.focus();
      field.value = text;
      field.dispatchEvent(new Event('input'));
      await new Promise((resolve) => setTimeout(resolve, 300));
      fixture.detectChanges();
    };
    const options = () =>
      [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container .lookup-panel__option')];
    return { fixture, draft, http, el, field, render, type, options, host: fixture.componentInstance };
  }

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  it('offers the upload\'s artists, Stopify\'s and "Create", and adds the picked one as a chip', async () => {
    const { draft, http, el, type, options, render, host } = setup();
    draft.load(readyPreview());

    await type('aq');
    http.expectOne((req) => req.url === '/api/v1/imports/lookup/artists').flush([OWN_ARTIST, OTHER_ARTIST]);
    await render();

    // Aqua is already in the upload, so Stopify's copy isn't listed twice; Aqua Timez isn't the user's.
    const labels = options().map((option) => option.querySelector('.lookup-panel__label')?.textContent?.trim());
    expect(labels).toEqual(['Aqua', 'Aqua Timez', 'Create artist "aq"']);
    expect(options()[1].disabled).toBe(true);

    options()[0].click();
    await render();
    expect(host.value()).toEqual([draft.artists()[0].id]);
    expect(el.querySelector('.lookup-chip')?.textContent).toContain('Aqua');
    expect(el.querySelector('.lookup-chip')?.getAttribute('data-state')).toBe('existing');
  });

  it('lets anyone be featured', async () => {
    const { http, type, options, render, host } = setup();
    host.role.set('featured');
    await render();

    await type('aqua t');
    http.expectOne((req) => req.url === '/api/v1/imports/lookup/artists').flush([OTHER_ARTIST]);
    await render();
    expect(options()[0].disabled).toBe(false);
  });

  it('creates a new artist once, however often it is typed', async () => {
    const { draft, http, type, options, render, host } = setup();
    await type('Lene');
    http.expectOne((req) => req.url === '/api/v1/imports/lookup/artists').flush([]);
    await render();
    options().at(-1)!.click();
    await render();

    expect(draft.artist(host.value()[0])).toMatchObject({ name: 'Lene', state: 'new' });
    expect(draft.createArtist('lene')).toBe(host.value()[0]);
  });

  it('asks who an unsure artist is when its chip is clicked', async () => {
    const { draft, el, render, options, host } = setup();
    draft.load(
      readyPreview({
        resolutions: { artists: [{ name: 'Aqua', match: 'close', candidates: [OWN_ARTIST] }], albums: [] },
      }),
    );
    host.value.set([draft.artists()[0].id]);
    await render();

    el.querySelector<HTMLButtonElement>('.lookup-chip__main')!.click();
    await render();
    expect(document.querySelector('.lookup-panel__heading')?.textContent).toContain('Who is "Aqua"?');
    options()[0].click();
    await render();

    expect(draft.artists()[0]).toMatchObject({ state: 'existing', option: OWN_ARTIST });
  });

  it('removes a chip with its button or Backspace', async () => {
    const { draft, el, field, render, host } = setup();
    draft.load(readyPreview());
    host.value.set([draft.artists()[0].id, draft.createArtist('René')]);
    await render();

    el.querySelector<HTMLButtonElement>('.lookup-chip__remove')!.click();
    await render();
    expect(host.value().length).toBe(1);

    field.dispatchEvent(new KeyboardEvent('keydown', { key: 'Backspace' }));
    await render();
    expect(host.value()).toEqual([]);
  });
});
