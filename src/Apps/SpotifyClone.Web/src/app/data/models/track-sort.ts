import { Track } from './catalog.models';

export const TRACK_SORTS = [
  { id: 'custom', label: 'Custom order' },
  { id: 'title', label: 'Title' },
  { id: 'artist', label: 'Artist' },
  { id: 'album', label: 'Album' },
  { id: 'added', label: 'Date added' },
  { id: 'duration', label: 'Duration' },
] as const;
export type TrackSortField = (typeof TRACK_SORTS)[number]['id'];

/** How a playlist's songs are arranged on the screen. */
export interface TrackSort {
  readonly field: TrackSortField;
  readonly descending: boolean;
}

/** The playlist's own order. */
export const CUSTOM_ORDER: TrackSort = { field: 'custom', descending: false };

/** Choosing a field again turns the order around, and a third time goes back to the playlist's own. */
export function nextSort(current: TrackSort, field: TrackSortField): TrackSort {
  if (field === 'custom') {
    return CUSTOM_ORDER;
  }
  const descendingFirst = field === 'added'; // The newest songs on top.
  if (current.field !== field) {
    return { field, descending: descendingFirst };
  }
  return current.descending === descendingFirst ? { field, descending: !descendingFirst } : CUSTOM_ORDER;
}

const collator = new Intl.Collator(undefined, { numeric: true, sensitivity: 'base' });
const byText = (text: (track: Track) => string) => (a: Track, b: Track) => collator.compare(text(a), text(b));
const byAlbum = byText((track) => track.album.name);

const comparers: Record<Exclude<TrackSortField, 'custom'>, (a: Track, b: Track) => number> = {
  title: byText((track) => track.title),
  artist: (a, b) => byText((track) => track.artists[0]?.name ?? '')(a, b) || byAlbum(a, b),
  album: byAlbum,
  added: (a, b) => addedAt(a) - addedAt(b),
  duration: (a, b) => a.durationSeconds - b.durationSeconds,
};

/** Songs that are alike keep the playlist's order. */
export function sortTracks(tracks: readonly Track[], { field, descending }: TrackSort): readonly Track[] {
  if (field === 'custom') {
    return tracks;
  }
  const compare = comparers[field];
  return [...tracks].sort((a, b) => (descending ? compare(b, a) : compare(a, b)));
}

/** The songs with every word of the search in their title, artists or album. Accents don't matter. */
export function filterTracks(tracks: readonly Track[], query: string): readonly Track[] {
  const words = fold(query).split(/\s+/).filter(Boolean);
  if (!words.length) {
    return tracks;
  }
  return tracks.filter((track) => {
    const text = fold([track.title, ...track.artists.map((artist) => artist.name), track.album.name].join(' '));
    return words.every((word) => text.includes(word));
  });
}

function addedAt(track: Track): number {
  return track.addedAt ? Date.parse(track.addedAt) : 0;
}

function fold(text: string): string {
  return text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
}
