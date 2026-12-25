import { Track } from './catalog.models';
import { CUSTOM_ORDER, TrackSort, filterTracks, nextSort, sortTracks } from './track-sort';

describe('track sort', () => {
  const song = (id: string, title: string, artist: string, album: string, durationSeconds: number, addedAt?: string): Track => ({
    id,
    title,
    artists: [{ id: artist, name: artist }],
    album: { id: album, name: album },
    cover: '',
    durationSeconds,
    addedAt,
  });
  const tracks = [
    song('1', 'Track 10', 'DESH', 'BAKPAKK', 200, '2026-12-01T00:00:00Z'),
    song('2', 'track 2', 'Azahriah', 'Skatulya', 100, '2026-12-03T00:00:00Z'),
    song('3', 'Árnyék', 'Azahriah', 'Memento', 300, '2026-12-02T00:00:00Z'),
  ];
  const sorted = (field: TrackSort['field'], descending = false) =>
    sortTracks(tracks, { field, descending }).map((track) => track.id);

  it('sorts by every column, both ways', () => {
    expect(sorted('custom')).toEqual(['1', '2', '3']);
    expect(sorted('title')).toEqual(['3', '2', '1']);
    expect(sorted('title', true)).toEqual(['1', '2', '3']);
    expect(sorted('artist')).toEqual(['3', '2', '1']);
    expect(sorted('album')).toEqual(['1', '3', '2']);
    expect(sorted('added', true)).toEqual(['2', '3', '1']);
    expect(sorted('duration')).toEqual(['2', '1', '3']);
  });

  it('turns around when a column is chosen again, then goes back to the own order', () => {
    const once = nextSort(CUSTOM_ORDER, 'title');
    expect(once).toEqual({ field: 'title', descending: false });
    const twice = nextSort(once, 'title');
    expect(twice).toEqual({ field: 'title', descending: true });
    expect(nextSort(twice, 'title')).toEqual(CUSTOM_ORDER);
    expect(nextSort(twice, 'custom')).toEqual(CUSTOM_ORDER);
    // The newest first.
    const added = nextSort(twice, 'added');
    expect(added).toEqual({ field: 'added', descending: true });
    expect(nextSort(added, 'added')).toEqual({ field: 'added', descending: false });
  });

  it('finds songs by the words of their title, artists and album', () => {
    const found = (query: string) => filterTracks(tracks, query).map((track) => track.id);
    expect(found('  ')).toEqual(['1', '2', '3']);
    expect(found('arnyek')).toEqual(['3']);
    expect(found('AZAH track')).toEqual(['2']);
    expect(found('bak desh')).toEqual(['1']);
    expect(found('nothing')).toEqual([]);
  });
});
