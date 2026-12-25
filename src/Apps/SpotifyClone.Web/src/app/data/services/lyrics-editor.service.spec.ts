import { TestBed } from '@angular/core/testing';
import { ApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { ToastService } from '@core/notifications/toast.service';
import { DownloadStore } from './downloads/download-store';
import { LyricsEditor } from './lyrics-editor.service';
import { LyricsService } from './lyrics.service';
import { Track } from '../models/catalog.models';
import { playbackTestBed } from '../../testing/playback.harness';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { flushLyrics, isLyricsRequest, syncedLyricsDto } from '../../testing/lyrics.fixtures';

const song = (ownerIds?: Track['ownerIds']): Track => ({
  id: 't1',
  title: 'Song t1',
  artists: [],
  album: { id: 'a1', name: 'BAKPAKK' },
  cover: '',
  durationSeconds: 180,
  ownerIds,
});

describe('LyricsEditor', () => {
  function setup(role = 'Creator') {
    const bed = playbackTestBed();
    const auth = TestBed.inject(AuthStore) as unknown as ReturnType<typeof mockAuthStore>['mock'];
    auth.user.set({ ...TEST_USER, role });
    return { ...bed, auth, editor: TestBed.inject(LyricsEditor), toast: vi.spyOn(TestBed.inject(ToastService), 'show') };
  }

  it('lets creators edit songs whose main artists are all theirs', () => {
    const { editor, auth } = setup();
    expect(editor.canEdit(song(['u1', 'u1']))).toBe(true);
    expect(editor.canEdit(song(['u1', 'someone-else']))).toBe(false);
    expect(editor.canEdit(song([null]))).toBe(false);
    expect(editor.canEdit(song([]))).toBe(false);
    // From search, where the owners aren't known.
    expect(editor.canEdit(song())).toBe(false);

    auth.user.set({ ...TEST_USER, role: 'Listener' });
    expect(editor.canEdit(song(['u1']))).toBe(false);
    auth.user.set(null);
    expect(editor.canEdit(song(['u1']))).toBe(false);
  });

  it('lets admins edit every song', () => {
    const { editor } = setup('Admin');
    expect(editor.canEdit(song(['someone-else']))).toBe(true);
    expect(editor.canEdit(song())).toBe(true);
  });

  it('saves the lyrics and shows them if the song is playing', async () => {
    const { editor, http, startPlaying, settle, toast } = setup();
    await startPlaying({ kind: 'album', id: 'a1' }, 't1');
    await settle();
    expect(TestBed.inject(LyricsService).available()).toBe(false);

    const lines = [{ text: 'A line', startMs: null }];
    editor.save(song(['u1']), lines).subscribe();
    http.expectOne((req) => req.method === 'PUT' && req.url === '/api/v1/tracks/t1/lyrics').flush(null);
    TestBed.tick();
    flushLyrics(http, syncedLyricsDto());
    await settle();
    expect(TestBed.inject(LyricsService).available()).toBe(true);
    expect(toast).toHaveBeenCalledWith('Lyrics saved.');
  });

  it('changes the copy that was downloaded', () => {
    const { editor, http } = setup();
    const update = vi.spyOn(TestBed.inject(DownloadStore), 'updateLyrics').mockResolvedValue();
    const lines = [{ text: 'A line', startMs: 500 }];
    editor.save(song(['u1']), lines).subscribe();
    editor.remove(song(['u1'])).subscribe();
    http.match('/api/v1/tracks/t1/lyrics').forEach((req) => req.flush(null));
    expect(update.mock.calls.map(([lyrics]) => [...lyrics])).toEqual([
      [['t1', { synced: true, lines, provider: null }]],
      [['t1', null]],
    ]);
  });

  it("removes lyrics without reloading another song's", async () => {
    const { editor, http, startPlaying, settle, toast } = setup();
    await startPlaying({ kind: 'album', id: 'a1' }, 't2');
    await settle();

    editor.remove(song(['u1'])).subscribe();
    http.expectOne((req) => req.method === 'DELETE' && req.url === '/api/v1/tracks/t1/lyrics').flush(null);
    TestBed.tick();
    http.expectNone(isLyricsRequest);
    expect(toast).toHaveBeenCalledWith('Lyrics removed.');
  });

  it('looks lyrics up without saving them', () => {
    const { editor, http, toast } = setup();
    const results: unknown[] = [];
    editor.find(song(['u1'])).subscribe((lyrics) => results.push(lyrics));
    http.expectOne('/api/v1/tracks/t1/lyrics/suggestion').flush({ isSynced: false, provider: 'LRCLIB', lines: [] });
    editor.find(song(['u1'])).subscribe({ error: (e: ApiError) => results.push(e.status) });
    http
      .expectOne('/api/v1/tracks/t1/lyrics/suggestion')
      .flush({ title: 'Lyrics.ProviderUnavailable' }, { status: 503, statusText: 'Service Unavailable' });
    expect(results).toEqual([{ synced: false, provider: 'LRCLIB', lines: [] }, 503]);
    expect(toast).not.toHaveBeenCalled();
  });

  it('passes errors on for the dialog', () => {
    const { editor, http, toast } = setup();
    let error: unknown;
    editor.save(song(['u1']), []).subscribe({ error: (e: unknown) => (error = e) });
    http.expectOne('/api/v1/tracks/t1/lyrics').flush({ title: 'Track.NotOwned' }, { status: 400, statusText: 'Bad Request' });
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).has('Track.NotOwned')).toBe(true);
    expect(toast).not.toHaveBeenCalled();
  });
});
