import { TestBed } from '@angular/core/testing';
import { CUSTOM_ORDER } from '../models/track-sort';
import { TrackListSettings } from './track-list-settings.service';

describe('TrackListSettings', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  /** Like after a reload of the page. */
  function open(): TrackListSettings {
    TestBed.resetTestingModule();
    return TestBed.inject(TrackListSettings);
  }

  it('remembers the look, and the order of each playlist', () => {
    const settings = open();
    expect(settings.compact()).toBe(false);
    expect(settings.sortOf('p1')).toEqual(CUSTOM_ORDER);
    settings.compact.set(true);
    settings.setSort('p1', { field: 'title', descending: true });
    settings.setSort('p2', { field: 'album', descending: false });
    settings.setSort('p2', CUSTOM_ORDER);
    TestBed.tick();

    const again = open();
    expect(again.compact()).toBe(true);
    expect(again.sortOf('p1')).toEqual({ field: 'title', descending: true });
    expect(again.sortOf('p2')).toEqual(CUSTOM_ORDER);
    expect(JSON.parse(localStorage.getItem('stopify.track-list.sorts')!)).not.toHaveProperty('p2');
  });

  it('copes with what others left in the storage', () => {
    localStorage.setItem('stopify.track-list.sorts', '{"p1":{"field":"mood"},"p2":null,"p3":{"field":"artist"}}');
    localStorage.setItem('stopify.track-list.compact', '{oops');
    const settings = open();
    expect(settings.compact()).toBe(false);
    expect(settings.sortOf('p1')).toEqual(CUSTOM_ORDER);
    expect(settings.sortOf('p2')).toEqual(CUSTOM_ORDER);
    expect(settings.sortOf('p3')).toEqual({ field: 'artist', descending: false });
  });
});
