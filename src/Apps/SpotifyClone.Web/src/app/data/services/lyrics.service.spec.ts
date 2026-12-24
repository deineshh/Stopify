import { TestBed } from '@angular/core/testing';
import { LyricsService } from './lyrics.service';
import { playbackTestBed } from '../../testing/playback.harness';
import { flushLyrics, isLyricsRequest, plainLyricsDto, syncedLyricsDto } from '../../testing/lyrics.fixtures';

describe('LyricsService', () => {
  async function setup(lyrics?: object | null) {
    const bed = playbackTestBed();
    const service = TestBed.inject(LyricsService);
    if (lyrics !== undefined) {
      await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
      flushLyrics(bed.http, lyrics);
      await bed.settle();
    }
    return { ...bed, service };
  }

  it('loads nothing until something plays', async () => {
    const { service, http } = await setup();
    http.expectNone(isLyricsRequest);
    expect(service.available()).toBe(false);
    expect(service.activeLine()).toBe(-1);
  });

  it('loads the lyrics of every song that plays', async () => {
    const { service, http, startPlaying, settle } = await setup(syncedLyricsDto());
    expect(service.available()).toBe(true);
    expect(service.lyrics()?.lines[1].text).toBe('First line');

    await startPlaying({ kind: 'album', id: 'a1' }, 't2');
    // The last song's lyrics don't stay while the next ones load.
    expect(service.available()).toBe(false);
    expect(service.loading()).toBe(true);
    http.expectOne('/api/v1/tracks/t2/lyrics').flush(plainLyricsDto('t2'));
    await settle();
    expect(service.lyrics()?.synced).toBe(false);
  });

  it('knows a song without lyrics from a failure, which can be tried again', async () => {
    const { service, http, startPlaying, settle } = await setup(null);
    expect(service.available()).toBe(false);
    expect(service.failed()).toBe(false);

    await startPlaying({ kind: 'album', id: 'a1' }, 't2');
    http.expectOne('/api/v1/tracks/t2/lyrics').flush(null, { status: 500, statusText: 'Server Error' });
    await settle();
    expect(service.failed()).toBe(true);

    service.reload();
    TestBed.tick();
    http.expectOne('/api/v1/tracks/t2/lyrics').flush(syncedLyricsDto('t2'));
    await settle();
    expect(service.failed()).toBe(false);
    expect(service.available()).toBe(true);
  });

  it('follows the song line by line', async () => {
    const { service, engine } = await setup(syncedLyricsDto());
    const activeAt = (seconds: number) => {
      engine.currentTime.set(seconds);
      return service.activeLine();
    };
    expect(activeAt(0)).toBe(0);
    expect(activeAt(9.5)).toBe(0);
    expect(activeAt(10)).toBe(1);
    expect(activeAt(25)).toBe(2);
    expect(activeAt(170)).toBe(3);
    expect(activeAt(12)).toBe(1);
  });

  it('has no active line before the first one, or in lyrics without times', async () => {
    const { service, engine } = await setup({ ...syncedLyricsDto(), lines: [{ text: 'Late start', startMs: 5000 }] });
    expect(service.activeLine()).toBe(-1);

    TestBed.resetTestingModule();
    const plain = await setup(plainLyricsDto());
    engine.currentTime.set(100);
    expect(plain.service.activeLine()).toBe(-1);
  });

  it('jumps to a line', async () => {
    const { service, engine, http } = await setup(syncedLyricsDto());
    service.seekTo(service.lyrics()!.lines[2]);
    expect(engine.seek).toHaveBeenCalledWith(20);
    expect(service.activeLine()).toBe(2);
    http.expectOne('/api/v1/me/playback/seek').flush(null);

    service.seekTo({ text: 'No time', startMs: null });
    expect(engine.seek).toHaveBeenCalledTimes(1);
  });
});
