import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { AlbumPicker } from './album-picker';
import { ImportDraft } from '@data/services/import-draft.service';
import { provideTestDefaults } from '../../../testing/test-providers';
import { OWN_ALBUM, readyPreview } from '../../../testing/ingestion.fixtures';

@Component({
  imports: [AlbumPicker],
  template: `<app-album-picker label="Album" [value]="value()" (valueChange)="value.set($event)" />`,
  providers: [ImportDraft],
})
class Host {
  readonly value = signal<string | null>(null);
}

describe('AlbumPicker', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults()] });
    const fixture = TestBed.createComponent(Host);
    const draft = fixture.debugElement.injector.get(ImportDraft);
    const http = TestBed.inject(HttpTestingController);
    draft.load(readyPreview());
    fixture.componentInstance.value.set(draft.albums()[0].album.id);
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
    const labels = () =>
      [...document.querySelectorAll('.cdk-overlay-container .lookup-panel__label')].map((l) => l.textContent?.trim());
    const options = () => [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container .lookup-panel__option')];
    return { draft, http, field, render, type, labels, options, host: fixture.componentInstance };
  }

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  it('shows the current album until focused', () => {
    const { field } = setup();
    expect(field.value).toBe('Aquarium');
  });

  it('creates a new album from the typed title', async () => {
    const { draft, http, type, options, labels, render, host } = setup();
    await type('Singles');
    http.expectOne((req) => req.url === '/api/v1/imports/lookup/albums').flush([]);
    await render();
    expect(labels()).toEqual(['Create album "Singles"']);

    options()[0].click();
    await render();
    expect(draft.album(host.value())).toMatchObject({ title: 'Singles', state: 'new' });
  });

  it('picks an album on Stopify', async () => {
    const { draft, http, type, options, labels, render, host } = setup();
    await type('aqua');
    http.expectOne((req) => req.url === '/api/v1/imports/lookup/albums').flush([OWN_ALBUM]);
    await render();
    expect(labels()).toEqual(['Aquarium', 'Create album "aqua"']);

    options()[0].click();
    await render();
    expect(draft.album(host.value())).toMatchObject({ state: 'existing', option: OWN_ALBUM });
  });
});
