/** A line of lyrics. One without text is a pause (synced) or the gap between two verses. */
export interface LyricsLine {
  text: string;
  /** When it's sung, in milliseconds; `null` in lyrics that aren't synced. */
  startMs: number | null;
}

export interface Lyrics {
  /** Every line has a start time, so the lyrics can follow the song. Otherwise none has. */
  synced: boolean;
  lines: readonly LyricsLine[];
}

/** The lyrics of a song, as the API knows them. */
export interface TrackLyrics extends Lyrics {
  /** The database they were found in; `null` when a person wrote them. */
  provider: string | null;
}
