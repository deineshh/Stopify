import { HttpTestingController } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Track } from '@data/models/catalog.models';
import { PlayerService } from '@data/services/player.service';
import { LyricsDialogs } from './lyrics-dialogs';
import { playbackTestBed } from '../../../testing/playback.harness';
import { flushLyrics, plainLyricsDto, syncedLyricsDto } from '../../../testing/lyrics.fixtures';

const song: Track = {
  id: 't1',
  title: 'PANNONIA',
  artists: [],
  album: { id: 'a1', name: 'BAKPAKK' },
  cover: '',
  durationSeconds: 147,
  ownerIds: ['u1'],
};

describe('EditLyricsDialog', () => {
  async function open(lyrics: object | null) {
    const { http, engine } = playbackTestBed();
    await TestBed.inject(LyricsDialogs).edit(song);
    TestBed.tick();
    expect($('.edit-lyrics__state')?.textContent).toContain('Loading');
    flushLyrics(http, lyrics);
    await settle();
    return { http, engine };
  }

  async function settle() {
    TestBed.inject(ApplicationRef).tick();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.inject(ApplicationRef).tick();
  }

  const $ = <T extends Element = HTMLElement>(selector: string) => document.querySelector<T & HTMLElement>(selector);
  const field = () => $<HTMLTextAreaElement>('.edit-lyrics__text')!;
  const button = () => $<HTMLButtonElement>('.edit-lyrics [type="submit"]')!;
  const submit = () => $('form.edit-lyrics')!.dispatchEvent(new Event('submit', { cancelable: true }));
  async function write(text: string) {
    field().value = text;
    field().dispatchEvent(new Event('input'));
    await settle();
  }

  afterEach(() => {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  it("opens with the song's lyrics as text", async () => {
    await open(syncedLyricsDto());
    expect($('[role="dialog"]')?.getAttribute('aria-labelledby')).toBe('edit-lyrics-title');
    expect(field().value).toBe('[00:00.00]\n[00:10.00] First line\n[00:20.00] Second line\n[00:30.00] Third line');
    expect($('.edit-lyrics__status')?.textContent).toBe('3 lines, synced to the song');
    expect(document.activeElement).toBe(field());
  });

  it('adds lyrics to a song without any', async () => {
    const { http } = await open(null);
    expect(field().value).toBe('');
    expect(button().disabled).toBe(true);

    await write('One\n\nTwo\n');
    expect($('.edit-lyrics__status')?.textContent).toBe('2 lines, not synced');
    submit();
    const req = http.expectOne('/api/v1/tracks/t1/lyrics');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({
      lines: [
        { text: 'One', startMs: null },
        { text: '', startMs: null },
        { text: 'Two', startMs: null },
      ],
    });
    req.flush(null);
    await settle();
    expect($('.edit-lyrics')).toBeNull();
  });

  it("explains what's wrong and doesn't save it", async () => {
    const { http } = await open(null);
    await write('[00:01.00]One\nTwo');
    expect($('.edit-lyrics__status')?.textContent).toBe('Line 2 has no time. Give every line a time, or none.');
    expect(field().getAttribute('aria-invalid')).toBe('true');
    expect(button().disabled).toBe(true);
    submit();
    http.expectNone('/api/v1/tracks/t1/lyrics');
  });

  it('removes the lyrics when the text is cleared', async () => {
    const { http } = await open(plainLyricsDto());
    expect(button().textContent?.trim()).toBe('Save');
    await write('  ');
    expect(button().textContent?.trim()).toBe('Remove lyrics');
    submit();
    const req = http.expectOne('/api/v1/tracks/t1/lyrics');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
    await settle();
    expect($('.edit-lyrics')).toBeNull();
  });

  it('closes without a request when nothing changed', async () => {
    const { http } = await open(plainLyricsDto());
    submit();
    await settle();
    http.expectNone('/api/v1/tracks/t1/lyrics');
    expect($('.edit-lyrics')).toBeNull();
  });

  it('keeps the text when saving fails', async () => {
    const { http } = await open(null);
    await write('One');
    submit();
    http.expectOne('/api/v1/tracks/t1/lyrics').flush({ title: 'Track.NotOwned' }, { status: 400, statusText: 'Bad Request' });
    await settle();
    expect($('.dialog__error')?.textContent).toContain("Only the song's owner can change its lyrics.");
    expect(field().value).toBe('One');
    expect(button().disabled).toBe(false);
  });

  describe('looking them up', () => {
    const action = (label: string) =>
      [...document.querySelectorAll<HTMLButtonElement>('.edit-lyrics__action')].find((el) => el.textContent?.trim() === label);
    const status = () => $('.edit-lyrics__status')?.textContent;
    async function find(http: HttpTestingController, answer: object | null, error?: object) {
      action('Find lyrics')!.click();
      await settle();
      expect(action('Looking…')?.disabled).toBe(true);
      const options = error ?? (answer ? {} : { status: 204, statusText: 'No Content' });
      http.expectOne('/api/v1/tracks/t1/lyrics/suggestion').flush(answer, options);
      await settle();
    }
    const suggestion = () => ({ ...syncedLyricsDto(), provider: 'LRCLIB' });

    it('shows what was found for the user to check and save', async () => {
      const { http } = await open(null);
      await find(http, suggestion());
      expect(field().value).toContain('[00:10.00] First line');
      expect(status()).toBe('Found on LRCLIB: 3 lines, synced to the song');
      // There was nothing to go back to.
      expect(action('Undo')).toBeUndefined();

      submit();
      const req = http.expectOne('/api/v1/tracks/t1/lyrics');
      expect(req.request.method).toBe('PUT');
      expect(req.request.body.lines.length).toBe(4);
      req.flush(null);
    });

    it('can put back the text that was there', async () => {
      const { http } = await open(plainLyricsDto());
      await find(http, suggestion());
      action('Undo')!.click();
      await settle();
      expect(field().value).toBe('First line\n\nSecond line');
      expect(status()).toBe('2 lines, not synced');
      expect(action('Undo')).toBeUndefined();

      // Once it was changed, the found text is the user's own.
      await find(http, suggestion());
      await write('Something else');
      expect(action('Undo')).toBeUndefined();
      expect(status()).toBe('1 line, not synced');
    });

    it('says when there are none, and leaves the text alone', async () => {
      const { http } = await open(plainLyricsDto());
      await find(http, null);
      expect(status()).toBe('Nobody has added lyrics of this song yet.');
      expect(field().value).toBe('First line\n\nSecond line');

      await find(http, { title: 'Lyrics.ProviderUnavailable' }, { status: 503, statusText: 'Service Unavailable' });
      expect(status()).toBe("Couldn't look up the lyrics right now. Try again later.");
      expect(action('Find lyrics')?.disabled).toBe(false);
    });
  });

  it('gets the times from the song', async () => {
    const { http, engine } = await open(plainLyricsDto());
    const action = (label: string) =>
      [...document.querySelectorAll<HTMLButtonElement>('.edit-lyrics__action')].find((el) => el.textContent?.trim() === label);
    action('Sync')!.click();
    await settle();
    expect(field()).toBeNull();
    expect([...document.querySelectorAll('.lyrics-sync__text')].map((el) => el.textContent)).toEqual(['First line', 'Second line']);

    TestBed.inject(PlayerService).track.set(song);
    engine.hasSource.set(true);
    engine.playing.set(true);
    await settle();
    const button = $('.lyrics-sync__main')!;
    for (const seconds of [1.1, 2.6]) {
      engine.currentTime.set(seconds);
      button.dispatchEvent(new MouseEvent('pointerdown', { bubbles: true }));
      button.click();
      await settle();
    }
    button.click();
    http.match('/api/v1/me/playback/pause').forEach((req) => req.flush(null));
    await settle();
    expect(field().value).toBe('[00:01.00] First line\n[00:02.50] Second line');
    expect($('.edit-lyrics__status')?.textContent).toBe('2 lines, synced to the song');
    submit();
    http.expectOne((req) => req.method === 'PUT' && req.url === '/api/v1/tracks/t1/lyrics').flush(null);
  });

  it('can load them again after a failure', async () => {
    const { http } = playbackTestBed();
    await TestBed.inject(LyricsDialogs).edit(song);
    TestBed.tick();
    http.expectOne('/api/v1/tracks/t1/lyrics').flush(null, { status: 500, statusText: 'Server Error' });
    await settle();
    expect($('.edit-lyrics__state')?.textContent).toContain("Couldn't load the lyrics.");
    expect(button().disabled).toBe(true);

    $('.edit-lyrics__action')!.click();
    TestBed.tick();
    flushLyrics(http, plainLyricsDto());
    await settle();
    expect(field().value).toBe('First line\n\nSecond line');
  });
});
