/**
 * What plays after the current song while there's no connection. The same rules as the API's
 * `PlaybackQueue`: first what the user queued, then the rest of what's played, shuffled or not.
 */
export class LocalQueue {
  /** Added by the user, in that order. */
  private queued: string[] = [];
  /** The rest of the album, playlist…, in the order it plays. */
  private rest: string[] = [];
  /** The last one played last. */
  private previous: string[] = [];
  /** The album, playlist… in its own order. */
  private original: readonly string[] = [];

  get upcoming(): readonly string[] {
    return [...this.queued, ...this.rest];
  }

  get userQueue(): readonly string[] {
    return this.queued;
  }

  /** Plays something else, from `startId` or else its first song (shuffled: any). What the user queued stays. */
  replace(ids: readonly string[], startId: string | null, shuffled: boolean): string {
    this.original = ids;
    this.previous = [];
    const start = startId ?? (shuffled ? ids[Math.floor(Math.random() * ids.length)] : ids[0]);
    this.rest = shuffled ? shuffle(ids.filter((id) => id !== start)) : ids.slice(ids.indexOf(start) + 1);
    return start;
  }

  /** Null at the end; with `repeat` it starts over instead. */
  next(current: string, { repeat, shuffled }: { repeat: boolean; shuffled: boolean }): string | null {
    if (!this.queued.length && !this.rest.length && repeat) {
      this.rest = shuffled ? shuffle(this.original) : [...this.original];
    }
    const next = this.queued.shift() ?? this.rest.shift() ?? null;
    if (next !== null) {
      this.pushToPrevious(current);
    }
    return next;
  }

  /** Jumps ahead to a song and drops what's before it. False if it isn't there. */
  skipTo(id: string, current: string): boolean {
    const songs = this.queued.includes(id) ? this.queued : this.rest;
    const index = songs.indexOf(id);
    if (index < 0) {
      return false;
    }
    songs.splice(0, index + 1);
    this.pushToPrevious(current);
    return true;
  }

  /** The song before this one, which then plays after it again. Null if there's none. */
  back(current: string): string | null {
    const previous = this.previous.filter((id) => id !== current).at(-1);
    if (previous === undefined) {
      return null;
    }
    this.previous = this.previous.slice(0, this.previous.lastIndexOf(previous));
    (this.original.includes(current) ? this.rest : this.queued).unshift(current);
    return previous;
  }

  enqueue(ids: readonly string[]): void {
    this.queued.push(...ids.filter((id) => !this.queued.includes(id)));
  }

  /** From the original too, so repeating doesn't bring it back. */
  remove(id: string): void {
    const others = (songs: readonly string[]) => songs.filter((other) => other !== id);
    this.queued = others(this.queued);
    this.rest = others(this.rest);
    this.previous = others(this.previous);
    this.original = others(this.original);
  }

  setShuffled(shuffled: boolean): void {
    this.rest = shuffled ? shuffle(this.rest) : this.original.filter((id) => this.rest.includes(id));
  }

  clear(): void {
    this.queued = [];
    this.rest = [];
    this.previous = [];
    this.original = [];
  }

  private pushToPrevious(id: string): void {
    this.previous = [...this.previous.filter((other) => other !== id), id];
  }
}

function shuffle(ids: readonly string[]): string[] {
  const shuffled = [...ids];
  for (let last = shuffled.length - 1; last > 0; last--) {
    const other = Math.floor(Math.random() * (last + 1));
    [shuffled[last], shuffled[other]] = [shuffled[other], shuffled[last]];
  }
  return shuffled;
}
