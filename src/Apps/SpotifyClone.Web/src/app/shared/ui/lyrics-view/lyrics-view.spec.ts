import { TestBed } from '@angular/core/testing';
import { LyricsView } from './lyrics-view';
import { LyricsDialogs } from '../dialogs/lyrics-dialogs';
import { LyricsEditor } from '@data/services/lyrics-editor.service';
import { playbackTestBed } from '../../../testing/playback.harness';
import { flushLyrics, isLyricsRequest, plainLyricsDto, syncedLyricsDto } from '../../../testing/lyrics.fixtures';

describe('LyricsView', () => {
  const scrollTo = vi.fn();

  beforeEach(() => {
    // The test DOM can't scroll.
    scrollTo.mockClear();
    Element.prototype.scrollTo = scrollTo as unknown as Element['scrollTo'];
  });

  afterEach(() => {
    delete (Element.prototype as { scrollTo?: unknown }).scrollTo;
    vi.useRealTimers();
  });

  function create() {
    const bed = playbackTestBed();
    const fixture = TestBed.createComponent(LyricsView);
    // The place that uses it makes it scroll.
    (fixture.nativeElement as HTMLElement).style.overflowY = 'auto';
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const play = async (lyrics: object | null, trackId = 't1') => {
      await bed.startPlaying({ kind: 'album', id: 'a1' }, trackId);
      flushLyrics(bed.http, lyrics);
      await bed.settle();
    };
    const at = (seconds: number) => {
      bed.engine.currentTime.set(seconds);
      TestBed.tick();
    };
    return { ...bed, fixture, el, play, at };
  }

  const lines = (el: HTMLElement) => [...el.querySelectorAll<HTMLElement>('.lyrics-view__line')];
  const text = (el: HTMLElement) => el.textContent?.replace(/\s+/g, ' ').trim();

  it('marks the line being sung and the ones before it', async () => {
    const { el, play, at } = create();
    await play(syncedLyricsDto());
    expect(lines(el).length).toBe(4);
    // A pause has no text to click.
    expect(lines(el)[0].querySelector('.lyrics-view__pause')).toBeTruthy();
    expect(lines(el)[0].querySelector('button')).toBeNull();

    at(21);
    expect(lines(el).map((line) => line.className.replace('lyrics-view__line', '').trim())).toEqual(['sung', 'sung', 'active', '']);
    expect(lines(el).map((line) => line.getAttribute('aria-current'))).toEqual([null, null, 'true', null]);
  });

  it('jumps to a line when it is clicked', async () => {
    const { el, play, engine, http } = create();
    await play(syncedLyricsDto());
    lines(el)[3].querySelector('button')!.click();
    expect(engine.seek).toHaveBeenCalledWith(30);
    http.expectOne('/api/v1/me/playback/seek').flush(null);
  });

  it('scrolls along with the song, but not right after the user scrolled', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    const { el, play, at } = create();
    await play(syncedLyricsDto());
    // Where the song is, without an animation.
    expect(scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ behavior: 'instant' }));

    scrollTo.mockClear();
    at(10);
    expect(scrollTo).toHaveBeenCalledTimes(1);
    expect(scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ behavior: 'smooth' }));
    // Nothing to do until the next line.
    at(11);
    expect(scrollTo).toHaveBeenCalledTimes(1);

    el.dispatchEvent(new Event('wheel'));
    at(20);
    expect(scrollTo).toHaveBeenCalledTimes(1);

    vi.setSystemTime(Date.now() + 5000);
    at(30);
    expect(scrollTo).toHaveBeenCalledTimes(2);
  });

  it('follows again when the user picks a line', async () => {
    const { el, play, http } = create();
    await play(syncedLyricsDto());
    scrollTo.mockClear();
    el.dispatchEvent(new Event('wheel'));
    lines(el)[2].querySelector('button')!.click();
    TestBed.tick();
    expect(scrollTo).toHaveBeenCalledTimes(1);
    http.expectOne('/api/v1/me/playback/seek').flush(null);
  });

  it('starts at the top for the next song', async () => {
    const { el, play } = create();
    await play(syncedLyricsDto());
    el.dispatchEvent(new Event('wheel'));
    scrollTo.mockClear();
    await play(plainLyricsDto('t2'), 't2');
    expect(scrollTo).toHaveBeenLastCalledWith({ top: 0, behavior: 'instant' });
  });

  it("shows plain lyrics as text and says they aren't synced", async () => {
    const { el, play } = create();
    await play(plainLyricsDto());
    expect(lines(el).map((line) => line.textContent?.trim())).toEqual(['First line', '', 'Second line']);
    expect(el.querySelector('button')).toBeNull();
    expect(el.querySelector('.lyrics-view__note')?.textContent).toContain("aren't synced");
  });

  it('says where lyrics are from that nobody here wrote', async () => {
    const { el, play } = create();
    await play({ ...syncedLyricsDto(), provider: 'LRCLIB' });
    expect(text(el.querySelector('.lyrics-view__note')!)).toBe('Lyrics from LRCLIB');

    await play({ ...plainLyricsDto('t2'), provider: 'LRCLIB' }, 't2');
    expect(text(el.querySelector('.lyrics-view__note')!)).toBe("These lyrics aren't synced to the song. Lyrics from LRCLIB");

    await play(syncedLyricsDto('t1'));
    expect(el.querySelector('.lyrics-view__note')).toBeNull();
  });

  it('explains why there is nothing to show', async () => {
    const { el, play, http, startPlaying, settle } = create();
    expect(text(el)).toBe('Play a song to see its lyrics.');

    await play(null);
    expect(text(el)).toBe('No lyrics for this song yet.');

    await startPlaying({ kind: 'album', id: 'a1' }, 't2');
    expect(el.querySelector('[role="status"]')?.textContent).toContain('Loading lyrics');
    http.expectOne(isLyricsRequest).flush(null, { status: 500, statusText: 'Server Error' });
    await settle();
    expect(el.querySelector('[role="alert"]')?.textContent).toContain("Couldn't load the lyrics.");

    el.querySelector('button')!.click();
    TestBed.tick();
    http.expectOne('/api/v1/tracks/t2/lyrics').flush(plainLyricsDto('t2'));
    await settle();
    expect(lines(el).length).toBe(3);
  });

  it("offers to add lyrics to the user's own songs", async () => {
    const { el, play } = create();
    vi.spyOn(TestBed.inject(LyricsEditor), 'canEdit').mockReturnValue(true);
    const edit = vi.spyOn(TestBed.inject(LyricsDialogs), 'edit').mockResolvedValue();
    await play(null);
    const button = el.querySelector('button')!;
    expect(button.textContent).toBe('Add lyrics');
    button.click();
    expect(edit).toHaveBeenCalledWith(expect.objectContaining({ id: 't1' }));
  });
});
