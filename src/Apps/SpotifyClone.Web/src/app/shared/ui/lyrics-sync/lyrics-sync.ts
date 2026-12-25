import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  afterRenderEffect,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { Track } from '@data/models/catalog.models';
import { LyricsLine } from '@data/models/lyrics.models';
import { PlayerService } from '@data/services/player.service';
import { DurationPipe } from '../../pipes/duration.pipe';

/** People press a little after they hear the line start. */
const REACTION_SECONDS = 0.1;
/** Going on starts this long before the line, to find into the song again. */
const RUN_UP_SECONDS = 3;

/**
 * Gives lyrics their times: the song plays, and the user presses a button (or the space bar)
 * whenever the next line starts.
 */
@Component({
  selector: 'app-lyrics-sync',
  imports: [DurationPipe, FaIconComponent],
  templateUrl: './lyrics-sync.html',
  styleUrl: './lyrics-sync.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LyricsSync {
  readonly track = input.required<Track>();
  /** What's sung, line by line. */
  readonly words = input.required<readonly string[]>();

  readonly finished = output<LyricsLine[]>();
  readonly cancelled = output<void>();

  protected readonly player = inject(PlayerService);
  private readonly main = viewChild.required<ElementRef<HTMLButtonElement>>('main');
  private readonly lines = viewChildren<ElementRef<HTMLElement>>('line');

  /** When the lines so far start, in seconds. */
  protected readonly starts = signal<readonly number[]>([]);
  protected readonly done = computed(() => this.starts().length === this.words().length);
  /** It's this song that's playing. */
  protected readonly running = computed(() => this.player.track()?.id === this.track().id && this.player.isPlaying());

  /** What the button is pressed with has done its work: the click that comes from it doesn't count. */
  private pressed = false;

  constructor() {
    afterNextRender(() => this.main().nativeElement.focus());
    afterRenderEffect(() => {
      const next = this.lines()[Math.min(this.starts().length, this.words().length - 1)];
      next?.nativeElement.scrollIntoView?.({ block: 'center' });
    });
  }

  // Pressing counts, not letting go: that's a tenth of a second or more later.

  protected onPointerDown(event: PointerEvent): void {
    this.pressed = event.button === 0 && !this.done();
    if (this.pressed) {
      this.press();
    }
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.repeat) {
      event.preventDefault();
      return;
    }
    this.pressed = (event.key === ' ' || event.key === 'Enter') && !this.done();
    if (this.pressed) {
      event.preventDefault();
      this.press();
    }
  }

  /** Finishes, or comes from a screen reader, which clicks without a pointer or a key. */
  protected onClick(): void {
    if (this.pressed) {
      this.pressed = false;
    } else if (this.done()) {
      this.finish();
    } else {
      this.press();
    }
  }

  /** The last line again: from a little before it. */
  protected back(): void {
    const again = this.starts().at(-1) ?? 0;
    this.starts.update((starts) => starts.slice(0, -1));
    this.playFrom(again - RUN_UP_SECONDS);
    this.main().nativeElement.focus();
  }

  private press(): void {
    if (!this.running()) {
      this.playFrom((this.starts().at(-1) ?? 0) - RUN_UP_SECONDS);
      return;
    }
    const last = this.starts().at(-1) ?? 0;
    const now = this.player.currentPosition();
    // Before the line before: the song is on its way there again.
    if (now >= last) {
      this.starts.update((starts) => [...starts, Math.max(last, now - REACTION_SECONDS)]);
    }
  }

  private playFrom(seconds: number): void {
    const { id } = this.track();
    if (this.player.track()?.id === id) {
      this.player.seekToSeconds(seconds);
      this.player.resume();
    } else {
      // Only this song, so that nothing else follows in the middle of it.
      this.player.play({ kind: 'search', trackIds: [id], trackId: id });
    }
  }

  private finish(): void {
    this.player.pause();
    const starts = this.starts();
    // Hundredths of a second, like in LRC files.
    this.finished.emit(this.words().map((text, index) => ({ text, startMs: Math.round(starts[index] * 100) * 10 })));
  }
}
