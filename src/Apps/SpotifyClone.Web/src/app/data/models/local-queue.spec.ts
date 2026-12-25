import { LocalQueue } from './local-queue';

describe('LocalQueue', () => {
  const once = { repeat: false, shuffled: false };

  function play(ids: string[], start: string | null = null, shuffled = false) {
    const queue = new LocalQueue();
    const first = queue.replace(ids, start, shuffled);
    return { queue, first };
  }

  it('plays the rest in order, then stops or starts over', () => {
    const { queue, first } = play(['a', 'b', 'c'], 'b');
    expect(first).toBe('b');
    expect(queue.next('b', once)).toBe('c');
    expect(queue.next('c', once)).toBeNull();
    expect(queue.next('c', { ...once, repeat: true })).toBe('a');
    expect(queue.upcoming).toEqual(['b', 'c']);
  });

  it('plays what the user queued first, each song once, and keeps it when something else plays', () => {
    const { queue } = play(['a', 'b']);
    queue.enqueue(['x', 'y']);
    queue.enqueue(['x']);
    expect(queue.upcoming).toEqual(['x', 'y', 'b']);
    expect(queue.next('a', once)).toBe('x');
    queue.replace(['c', 'd'], null, false);
    expect(queue.upcoming).toEqual(['y', 'd']);
  });

  it('goes back through what was played', () => {
    const { queue } = play(['a', 'b', 'c']);
    queue.enqueue(['x']);
    queue.next('a', once); // x
    queue.next('x', once); // b
    expect(queue.back('b')).toBe('x');
    expect(queue.upcoming).toEqual(['b', 'c']);
    expect(queue.back('x')).toBe('a');
    // Not one of the album's songs: it's one the user queued.
    expect(queue.userQueue).toEqual(['x']);
    expect(queue.back('a')).toBeNull();
  });

  it('jumps ahead to a song, but not to one that is not there', () => {
    const { queue } = play(['a', 'b', 'c', 'd']);
    queue.enqueue(['x']);
    expect(queue.skipTo('c', 'a')).toBe(true);
    expect(queue.upcoming).toEqual(['x', 'd']);
    expect(queue.back('c')).toBe('a');
    expect(queue.skipTo('nope', 'a')).toBe(false);
  });

  it('shuffles the rest and puts it back in order', () => {
    const ids = Array.from({ length: 30 }, (_, index) => String(index));
    const { queue, first } = play(ids, '5', true);
    expect(first).toBe('5');
    expect([...queue.upcoming].sort()).toEqual(ids.filter((id) => id !== '5').sort());
    expect(queue.upcoming).not.toEqual(ids.filter((id) => id !== '5'));
    queue.setShuffled(false);
    expect(queue.upcoming).toEqual(ids.filter((id) => id !== '5'));
    expect(ids).toContain(play(ids, null, true).first);
  });

  it('removes a song for good', () => {
    const { queue } = play(['a', 'b', 'c']);
    queue.remove('b');
    expect(queue.next('a', once)).toBe('c');
    expect(queue.next('c', { ...once, repeat: true })).toBe('a');
    expect(queue.upcoming).toEqual(['c']);
  });
});
