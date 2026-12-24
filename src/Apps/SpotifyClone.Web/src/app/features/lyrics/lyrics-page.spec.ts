import { TestBed } from '@angular/core/testing';
import { LyricsPage } from './lyrics-page';
import { tileColor } from '@data/api/catalog.mappers';
import { playbackTestBed } from '../../testing/playback.harness';
import { flushLyrics, syncedLyricsDto } from '../../testing/lyrics.fixtures';

describe('LyricsPage', () => {
  it("shows the current song's lyrics on its color", async () => {
    const { http, startPlaying, settle } = playbackTestBed();
    const fixture = TestBed.createComponent(LyricsPage);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Play a song to see its lyrics.');
    expect(el.style.getPropertyValue('--lyrics-page-color')).toBe('');

    await startPlaying({ kind: 'album', id: 'a1' }, 't1');
    flushLyrics(http, syncedLyricsDto());
    await settle();
    expect(el.querySelectorAll('.lyrics-view__line').length).toBe(4);
    expect(el.style.getPropertyValue('--lyrics-page-color')).toBe(tileColor('t1'));
  });
});
