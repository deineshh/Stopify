import { TestBed } from '@angular/core/testing';
import { NEVER } from 'rxjs';
import { Connection } from '@core/connection/connection';
import { DownloadStore } from './downloads/download-store';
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

  describe('of a downloaded song', () => {
    const here = { synced: false, provider: null, lines: [{ text: 'From this device', startMs: null }] };

    /** `online: false`: the app was opened without a connection, and doesn't know its downloads until `open()`. */
    function download({ online = true } = {}) {
      const connection = TestBed.inject(Connection);
      const downloads = TestBed.inject(DownloadStore);
      const has = vi.spyOn(downloads, 'has').mockReturnValue(online);
      vi.spyOn(downloads, 'lyrics').mockResolvedValue(here);
      const update = vi.spyOn(downloads, 'updateLyrics').mockResolvedValue();
      if (!online) {
        vi.spyOn(connection, 'online').mockReturnValue(false);
        vi.spyOn(connection, 'whenOnline').mockReturnValue(NEVER);
      }
      const open = () => {
        has.mockReturnValue(true);
        downloads.opened.next();
      };
      return { update, open };
    }
    const next = async () => {
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
    };

    it('are there right away, and brought up to date', async () => {
      const { service, http, startPlaying } = await setup();
      const { update } = download();
      await startPlaying({ kind: 'album', id: 'a1' }, 't1');
      await next();
      expect(service.lyrics()).toEqual(here);
      expect(service.loading()).toBe(false);

      http.expectOne('/api/v1/tracks/t1/lyrics').flush(syncedLyricsDto());
      await next();
      expect(service.lyrics()?.synced).toBe(true);
      expect(update).toHaveBeenCalledWith(new Map([['t1', service.lyrics()]]));
    });

    it('stay when the latest ones can not be loaded', async () => {
      const { service, http, startPlaying } = await setup();
      download();
      await startPlaying({ kind: 'album', id: 'a1' }, 't1');
      await next();
      http.expectOne('/api/v1/tracks/t1/lyrics').flush(null, { status: 500, statusText: 'Server Error' });
      await next();
      expect(service.lyrics()).toEqual(here);
      expect(service.failed()).toBe(false);
    });

    it('come without a connection, once the downloads are known', async () => {
      const { service, http } = await setup(null);
      const { open } = download({ online: false });
      service.reload();
      await next();
      expect(service.failed()).toBe(true);
      http.expectNone(isLyricsRequest);

      open();
      await next();
      expect(service.lyrics()).toEqual(here);
      http.expectOne('/api/v1/tracks/t1/lyrics').error(new ProgressEvent('error'));
      await next();
      expect(service.lyrics()).toEqual(here);
    });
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
