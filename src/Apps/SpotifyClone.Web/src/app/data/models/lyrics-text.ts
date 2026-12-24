import { Lyrics, LyricsLine } from './lyrics.models';

/** The API's limits (`LyricsLine.MaxLength` and `LyricsLinesRules.MaxCount`). */
export const LYRICS_LINE_MAX_LENGTH = 300;
export const LYRICS_MAX_LINES = 500;

/** What typed or pasted lyrics turned into. */
export interface ParsedLyrics extends Lyrics {
  /** Why they can't be saved, or `null`. Text without any lyrics has no lines and no problem. */
  problem: string | null;
}

/** LRC's `[01:23.45]`; hundredths and milliseconds are both common. */
const TIME_TAG = /\[(\d{1,3}):([0-5]?\d)(?:[.:](\d{1,3}))?\]/g;
/** A line can start with several: a chorus that's sung more than once. */
const LEADING_TIME_TAGS = /^(?:\[\d{1,3}:[0-5]?\d(?:[.:]\d{1,3})?\]\s*)+/;
/** Per-word times (`<01:23.45>`) in enhanced LRC. */
const WORD_TIME_TAGS = /<\d{1,3}:[0-5]?\d(?:[.:]\d{1,3})?>\s*/g;
/** LRC's header (`[ar:…]`). By name, because `[Verse 1: Someone]` is part of the lyrics. */
const HEADER_TAG = /^\[(ar|al|ti|au|by|length|offset|re|tool|ve):(.*)\]$/i;

/** Reads lyrics as people paste them: LRC (synced) or plain text. */
export function parseLyrics(text: string): ParsedLyrics {
  const lines: LyricsLine[] = [];
  let offsetMs = 0;
  let firstUntimed: number | null = null;
  let firstTooLong: number | null = null;

  text.split(/\r\n|\r|\n/).forEach((raw, index) => {
    const line = cleanLine(raw);
    const header = HEADER_TAG.exec(line);
    if (header) {
      offsetMs = header[1].toLowerCase() === 'offset' ? Number.parseInt(header[2], 10) || 0 : offsetMs;
      return;
    }

    const times = LEADING_TIME_TAGS.exec(line)?.[0];
    const words = times ? line.slice(times.length).replace(WORD_TIME_TAGS, ' ').replace(/ {2,}/g, ' ').trim() : line;
    if (words.length > LYRICS_LINE_MAX_LENGTH) {
      firstTooLong ??= index + 1;
    }
    if (times) {
      lines.push(...[...times.matchAll(TIME_TAG)].map((time) => ({ text: words, startMs: toMilliseconds(time) })));
    } else {
      firstUntimed ??= words ? index + 1 : null;
      lines.push({ text: words, startMs: null });
    }
  });

  const synced = lines.some((line) => line.startMs !== null);
  const result = synced ? inSongOrder(lines, offsetMs) : withoutExtraGaps(lines);
  return { synced, lines: result, problem: findProblem(result, synced ? firstUntimed : null, firstTooLong) };
}

/** Lyrics as LRC (or plain text when they aren't synced); `parseLyrics` reads them back unchanged. */
export function formatLyrics(lyrics: Lyrics): string {
  return lyrics.lines
    .map((line) => (line.startMs === null ? line.text : `[${formatTime(line.startMs)}] ${line.text}`.trimEnd()))
    .join('\n');
}

/** The API refuses control characters; a tab is the only one people paste. */
function cleanLine(raw: string): string {
  return raw
    .replace(/\t/g, ' ')
    .replace(/[\p{Cc}\uFEFF]/gu, '')
    .trim();
}

function toMilliseconds([, minutes, seconds, fraction = '']: RegExpMatchArray): number {
  return (Number(minutes) * 60 + Number(seconds)) * 1000 + Number(fraction.padEnd(3, '0'));
}

function formatTime(milliseconds: number): string {
  const minutes = Math.floor(milliseconds / 60_000);
  const seconds = Math.floor((milliseconds % 60_000) / 1000);
  const fraction = String(milliseconds % 1000).padStart(3, '0');
  // Hundredths, as LRC has them, unless that would change the time.
  return `${pad(minutes)}:${pad(seconds)}.${fraction.endsWith('0') ? fraction.slice(0, 2) : fraction}`;
}

const pad = (value: number) => String(value).padStart(2, '0');

/** A positive offset means the lyrics show up sooner. */
function inSongOrder(lines: readonly LyricsLine[], offsetMs: number): LyricsLine[] {
  return lines
    .flatMap(({ text, startMs }) => (startMs === null ? [] : [{ text, startMs: Math.max(0, startMs - offsetMs) }]))
    .sort((a, b) => a.startMs - b.startMs);
}

/** No empty lines at the ends, and one at a time in between. */
function withoutExtraGaps(lines: readonly LyricsLine[]): LyricsLine[] {
  return lines.filter(
    (line, index) => line.text || (index > 0 && lines[index - 1].text && lines.slice(index).some((later) => later.text)),
  );
}

function findProblem(lines: readonly LyricsLine[], untimedLine: number | null, tooLongLine: number | null): string | null {
  if (untimedLine !== null) {
    return `Line ${untimedLine} has no time. Give every line a time, or none.`;
  }
  if (tooLongLine !== null) {
    return `Line ${tooLongLine} is longer than ${LYRICS_LINE_MAX_LENGTH} characters.`;
  }
  if (lines.length > LYRICS_MAX_LINES) {
    return `Lyrics can have at most ${LYRICS_MAX_LINES} lines.`;
  }
  return lines.length && lines.every((line) => !line.text) ? "These lines have times but no words." : null;
}
