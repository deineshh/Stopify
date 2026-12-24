import { LYRICS_LINE_MAX_LENGTH, LYRICS_MAX_LINES, formatLyrics, parseLyrics } from './lyrics-text';

describe('parseLyrics', () => {
  const parse = (...lines: string[]) => parseLyrics(lines.join('\n'));

  it('reads plain text, with single gaps between verses', () => {
    expect(parse('', 'First verse', '  still the first ', '', '', 'Second verse', '')).toEqual({
      synced: false,
      lines: [
        { text: 'First verse', startMs: null },
        { text: 'still the first', startMs: null },
        { text: '', startMs: null },
        { text: 'Second verse', startMs: null },
      ],
      problem: null,
    });
  });

  it('reads LRC: hundredths, milliseconds or neither, and pauses', () => {
    expect(parse('[00:01.50]One', '[00:12.345] Two', '[01:02]Three', '[01:10.00]')).toEqual({
      synced: true,
      lines: [
        { text: 'One', startMs: 1500 },
        { text: 'Two', startMs: 12_345 },
        { text: 'Three', startMs: 62_000 },
        { text: '', startMs: 70_000 },
      ],
      problem: null,
    });
  });

  it('puts a line with several times wherever it is sung', () => {
    const { lines } = parse('[00:10.00][00:30.00]Chorus', '[00:20.00]Verse');
    expect(lines.map((line) => `${line.startMs} ${line.text}`)).toEqual(['10000 Chorus', '20000 Verse', '30000 Chorus']);
  });

  it('skips the header and applies its offset', () => {
    const { lines, problem } = parse('[ti:Song]', '[ar: Someone]', '[offset:+500]', '', '[00:00.20]One', '[00:02.00]Two');
    expect(problem).toBeNull();
    expect(lines).toEqual([
      { text: 'One', startMs: 0 },
      { text: 'Two', startMs: 1500 },
    ]);
  });

  it('drops the times of single words', () => {
    expect(parse('[00:01.00]<00:01.00>One <00:01.50>word <00:02.00>more').lines[0].text).toBe('One word more');
  });

  it('keeps section names, which look like tags', () => {
    expect(parse('[Verse 1: Someone]', 'A line', '[Chorus]').lines.map((line) => line.text)).toEqual([
      '[Verse 1: Someone]',
      'A line',
      '[Chorus]',
    ]);
  });

  it('cleans up what the API refuses', () => {
    expect(parseLyrics('\uFEFFOne\ttwo\r\nthree\u0007').lines.map((line) => line.text)).toEqual(['One two', 'three']);
  });

  it('has no lines and no problem without any text', () => {
    expect(parse('', '  ')).toEqual({ synced: false, lines: [], problem: null });
  });

  it('explains what has to change', () => {
    expect(parse('[ti:Song]', '[00:01.00]One', 'Two').problem).toBe('Line 3 has no time. Give every line a time, or none.');
    expect(parse('One', 'a'.repeat(LYRICS_LINE_MAX_LENGTH + 1)).problem).toBe('Line 2 is longer than 300 characters.');
    expect(parse(...Array<string>(LYRICS_MAX_LINES).fill('a')).problem).toBeNull();
    expect(parse(...Array<string>(LYRICS_MAX_LINES + 1).fill('a')).problem).toBe('Lyrics can have at most 500 lines.');
    expect(parse('[00:01.00]', '[00:02.00]').problem).toBe('These lines have times but no words.');
  });
});

describe('formatLyrics', () => {
  it('writes LRC that reads back unchanged', () => {
    const lyrics = {
      synced: true,
      lines: [
        { text: '', startMs: 0 },
        { text: 'One', startMs: 1500 },
        { text: 'Two', startMs: 12_345 },
        { text: 'Late', startMs: 6_030_070 },
      ],
    };
    expect(formatLyrics(lyrics)).toBe('[00:00.00]\n[00:01.50] One\n[00:12.345] Two\n[100:30.07] Late');
    expect(parseLyrics(formatLyrics(lyrics))).toEqual({ ...lyrics, problem: null });
  });

  it('writes plain text for lyrics without times', () => {
    const lyrics = {
      synced: false,
      lines: [
        { text: 'One', startMs: null },
        { text: '', startMs: null },
        { text: 'Two', startMs: null },
      ],
    };
    expect(formatLyrics(lyrics)).toBe('One\n\nTwo');
    expect(parseLyrics(formatLyrics(lyrics))).toEqual({ ...lyrics, problem: null });
  });
});
