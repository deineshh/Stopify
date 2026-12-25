import { Injectable, effect, signal } from '@angular/core';
import { CUSTOM_ORDER, TRACK_SORTS, TrackSort } from '../models/track-sort';

const COMPACT_KEY = 'stopify.track-list.compact';
const SORTS_KEY = 'stopify.track-list.sorts';

/** How the user wants to see their lists of songs. Remembered on this device. */
@Injectable({ providedIn: 'root' })
export class TrackListSettings {
  /** Low rows without covers. */
  readonly compact = signal(read(COMPACT_KEY) === true);
  /** By the playlist's id; the ones in their own order aren't in here. */
  private readonly sorts = signal(readSorts());

  constructor() {
    effect(() => store(COMPACT_KEY, this.compact()));
    effect(() => store(SORTS_KEY, this.sorts()));
  }

  sortOf(playlistId: string): TrackSort {
    return this.sorts()[playlistId] ?? CUSTOM_ORDER;
  }

  setSort(playlistId: string, sort: TrackSort): void {
    this.sorts.update(({ [playlistId]: _, ...others }) =>
      sort.field === 'custom' ? others : { ...others, [playlistId]: sort },
    );
  }
}

function readSorts(): Readonly<Record<string, TrackSort>> {
  const stored = read(SORTS_KEY);
  if (typeof stored !== 'object' || stored === null) {
    return {};
  }
  return Object.fromEntries(
    Object.entries(stored as Record<string, Partial<TrackSort> | null>).flatMap(([id, sort]) => {
      const field = TRACK_SORTS.find((option) => option.id === sort?.field)?.id;
      return field ? [[id, { field, descending: sort?.descending === true }]] : [];
    }),
  );
}

function read(key: string): unknown {
  try {
    return JSON.parse(globalThis.localStorage?.getItem(key) ?? 'null');
  } catch {
    return null;
  }
}

function store(key: string, value: unknown): void {
  try {
    globalThis.localStorage?.setItem(key, JSON.stringify(value));
  } catch {
    // Storage full or blocked: it just isn't remembered.
  }
}
