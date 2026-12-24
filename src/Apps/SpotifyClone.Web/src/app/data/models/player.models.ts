export type RepeatMode = 'off' | 'all' | 'one';

/** What the server builds the queue from. An artist plays their most played songs. */
export type PlaybackContextRef = CollectionContext | SearchContext;

/** Something a play button can start: a context, optionally from one of its songs. */
export type PlaybackTarget = (CollectionContext & { trackId?: string }) | (SearchContext & { trackId: string });

interface CollectionContext {
  kind: 'album' | 'playlist' | 'artist';
  id: string;
}

/** The songs a search found, in order. */
interface SearchContext {
  kind: 'search';
  /** Not known for a session from before the page was loaded. */
  query?: string;
  trackIds: readonly string[];
}
