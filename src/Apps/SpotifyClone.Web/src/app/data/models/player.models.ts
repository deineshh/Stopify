export type RepeatMode = 'off' | 'all' | 'one';

/**
 * What the server builds the queue from. An artist, a genre and a mood play their most played
 * songs, a radio songs similar to the one its id is of, a mix is one of those made for the user.
 */
export type PlaybackContextRef = CollectionContext | SearchContext;

/** Something a play button can start: a context, optionally from one of its songs. */
export type PlaybackTarget = (CollectionContext & { trackId?: string }) | (SearchContext & { trackId: string });

export const COLLECTION_KINDS = ['album', 'playlist', 'artist', 'genre', 'mood', 'radio', 'mix'] as const;
/** Things with an id of their own that songs can be played from. */
export type CollectionKind = (typeof COLLECTION_KINDS)[number];

interface CollectionContext {
  kind: CollectionKind;
  id: string;
  /** A playlist's songs in the order they're on the screen, if that isn't its own. */
  trackIds?: readonly string[];
}

/** The songs a search found, in order. */
interface SearchContext {
  kind: 'search';
  /** Not known for a session from before the page was loaded. */
  query?: string;
  trackIds: readonly string[];
}
