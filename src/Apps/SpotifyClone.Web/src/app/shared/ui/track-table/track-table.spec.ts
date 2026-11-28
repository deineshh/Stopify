import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Track } from '@data/models/catalog.models';
import { TrackTable } from './track-table';
import { provideTestDefaults } from '../../../testing/test-providers';
import { mockAuthStore } from '../../../testing/auth-store.mock';

const song = (n: number): Track => ({
  id: `t${n}`,
  title: `Song ${n}`,
  artists: [{ id: 'a', name: 'Artist' }],
  album: { id: 'al', name: 'Album' },
  cover: '/c.webp',
  durationSeconds: 120,
});

@Component({
  imports: [TrackTable],
  template: `<app-track-table [tracks]="tracks()" [showHeader]="showHeader()" />`,
})
class Host {
  readonly tracks = signal<readonly Track[]>([song(1), song(2)]);
  readonly showHeader = signal(true);
}

describe('TrackTable', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), mockAuthStore('anonymous').provider] });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return { fixture, el, host: fixture.componentInstance, table: () => el.querySelector<HTMLElement>('app-track-table')! };
  }

  it('keeps a hidden header row collapsed, so the columns line up like on album and playlist pages', () => {
    const { fixture, el, host } = setup();
    expect(el.querySelector('thead')?.getAttribute('aria-hidden')).toBeNull();
    expect(el.querySelector('.track-table__header')?.classList).not.toContain('track-table__header--collapsed');

    host.showHeader.set(false);
    fixture.detectChanges();
    expect(el.querySelector('thead')?.getAttribute('aria-hidden')).toBe('true');
    expect(el.querySelector('.track-table__header')?.classList).toContain('track-table__header--collapsed');
  });

  it('makes room for three-digit row numbers from 100 songs on', () => {
    const { fixture, host, table } = setup();
    expect(table().style.getPropertyValue('--track-index-digits')).toBe('2');

    host.tracks.set(Array.from({ length: 100 }, (_, i) => song(i + 1)));
    fixture.detectChanges();
    expect(table().style.getPropertyValue('--track-index-digits')).toBe('3');
  });
});
