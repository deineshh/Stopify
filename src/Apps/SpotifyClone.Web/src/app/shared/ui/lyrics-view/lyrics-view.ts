import {
  ChangeDetectionStrategy,
  Component,
  DOCUMENT,
  DestroyRef,
  ElementRef,
  afterNextRender,
  afterRenderEffect,
  inject,
  viewChildren,
} from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { Track } from '@data/models/catalog.models';
import { Lyrics, LyricsLine } from '@data/models/lyrics.models';
import { LyricsEditor } from '@data/services/lyrics-editor.service';
import { LyricsService } from '@data/services/lyrics.service';
import { PlayerService } from '@data/services/player.service';
import { LyricsDialogs } from '../dialogs/lyrics-dialogs';

/** After the user scrolled, the lyrics stay where they are for this long. */
const HOLD_MS = 4000;
/** What the user scrolls with: wheel, touch, keyboard and dragging the scrollbar. */
const SCROLL_EVENTS = ['wheel', 'touchmove', 'keydown', 'pointerdown'] as const;
/** Where the line being sung is kept, from the top of the scrolling area. */
const ACTIVE_LINE_POSITION = 0.4;

/**
 * The current song's lyrics. Synced ones follow the song (the line being sung stays in view)
 * and a click on a line jumps there. Scrolls inside itself when the place that uses it gives it
 * a height and `overflow`, or else with the page around it. Sizes and colors are `--lyrics-*`.
 */
@Component({
  selector: 'app-lyrics-view',
  imports: [FaIconComponent],
  templateUrl: './lyrics-view.html',
  styleUrl: './lyrics-view.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LyricsView {
  protected readonly lyrics = inject(LyricsService);
  protected readonly player = inject(PlayerService);
  protected readonly editor = inject(LyricsEditor);
  private readonly dialogs = inject(LyricsDialogs);
  private readonly window = inject(DOCUMENT).defaultView;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  private readonly lines = viewChildren<ElementRef<HTMLElement>>('line');

  /** The lyrics on screen, to tell a new song from the next line. */
  private shown: Lyrics | null = null;
  /** Until when the user's own scrolling is left alone. */
  private heldUntil = 0;

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const scroller = this.scroller();
      const hold = () => (this.heldUntil = Date.now() + HOLD_MS);
      SCROLL_EVENTS.forEach((event) => scroller.addEventListener(event, hold, { passive: true }));
      destroyRef.onDestroy(() => SCROLL_EVENTS.forEach((event) => scroller.removeEventListener(event, hold)));
    });

    afterRenderEffect(() => {
      const lyrics = this.lyrics.lyrics();
      const line = this.lines()[this.lyrics.activeLine()]?.nativeElement;
      const opened = lyrics !== this.shown;
      this.shown = lyrics;
      if (lyrics && (opened || Date.now() >= this.heldUntil)) {
        this.scrollTo(line, opened);
      }
    });
  }

  protected seekTo(line: LyricsLine): void {
    // Following again: the user chose where to be.
    this.heldUntil = 0;
    this.lyrics.seekTo(line);
  }

  protected edit(track: Track): void {
    void this.dialogs.edit(track);
  }

  /** Scrolls a line to its place, or to the start before the first one. */
  private scrollTo(line: HTMLElement | undefined, instantly: boolean): void {
    const scroller = this.scroller();
    const top = line
      ? scroller.scrollTop +
        line.getBoundingClientRect().top -
        scroller.getBoundingClientRect().top -
        (scroller.clientHeight - line.offsetHeight) * ACTIVE_LINE_POSITION
      : 0;
    const reducedMotion = this.window?.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    scroller.scrollTo?.({ top, behavior: instantly || reducedMotion ? 'instant' : 'smooth' });
  }

  /** This element, or the closest one around it that scrolls. */
  private scroller(): HTMLElement {
    let element: HTMLElement | null = this.host;
    while (element && !/auto|scroll/.test(getComputedStyle(element).overflowY)) {
      element = element.parentElement;
    }
    return element ?? this.host.ownerDocument.documentElement;
  }
}
