import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TagPicker } from './tag-picker';
import { TagOption } from '@data/models/ingestion.models';
import { provideTestDefaults } from '../../../testing/test-providers';

const GENRES: TagOption[] = [
  { id: 'g1', name: 'Hip-Hop' },
  { id: 'g2', name: 'Pop' },
  { id: 'g3', name: 'Rap' },
];

@Component({
  imports: [TagPicker],
  template: `<app-tag-picker label="Genres" noun="genres" [options]="options()" [value]="value()" [invalid]="invalid()" (valueChange)="value.set($event)" />`,
})
class Host {
  readonly options = signal(GENRES);
  readonly value = signal<string[]>([]);
  readonly invalid = signal(false);
}

describe('TagPicker', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults()] });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const field = el.querySelector<HTMLInputElement>('.lookup__input')!;
    const render = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const key = (k: string) => field.dispatchEvent(new KeyboardEvent('keydown', { key: k }));
    const panelText = () => document.querySelector('.cdk-overlay-container .lookup-panel')?.textContent ?? '';
    return { el, field, render, key, panelText, host: fixture.componentInstance };
  }

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((c) => (c.innerHTML = '')));

  it('filters while typing and picks with Enter, keeping the list open for more', async () => {
    const { el, field, render, key, panelText, host } = setup();
    field.focus();
    field.value = 'ra';
    field.dispatchEvent(new Event('input'));
    await render();
    expect(panelText()).toContain('Rap');
    expect(panelText()).not.toContain('Pop');

    key('Enter');
    await render();
    expect(host.value()).toEqual(['g3']);
    expect(el.querySelector('.lookup-chip')?.textContent).toContain('Rap');
    expect(field.value).toBe('');
    // Already chosen ones leave the list.
    expect(panelText()).not.toContain('Rap');
  });

  it('says so when nothing matches, and removes the last chip with Backspace', async () => {
    const { field, render, key, panelText, host } = setup();
    host.value.set(['g1', 'g2']);
    await render();
    field.focus();
    field.value = 'jazz';
    field.dispatchEvent(new Event('input'));
    await render();
    expect(panelText()).toContain('No genres match "jazz".');

    field.value = '';
    field.dispatchEvent(new Event('input'));
    key('Backspace');
    await render();
    expect(host.value()).toEqual(['g1']);
  });

  it('turns red when required and empty', async () => {
    const { el, render, host } = setup();
    host.invalid.set(true);
    await render();
    expect(el.querySelector('.lookup')?.classList).toContain('is-invalid');
  });
});
