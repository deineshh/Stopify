import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { ApiError } from '@core/api/api-error';
import { apiResource } from '@core/connection/api-resource';
import { Track } from '@data/models/catalog.models';
import { formatLyrics, parseLyrics } from '@data/models/lyrics-text';
import { LyricsLine } from '@data/models/lyrics.models';
import { LyricsEditor } from '@data/services/lyrics-editor.service';
import { LyricsSync } from '../lyrics-sync/lyrics-sync';

/**
 * Adds, changes or removes a song's lyrics as text: plain, or LRC with a time in front of every
 * line. Saving an empty field removes them. They can also be looked up, and get their times while
 * the song plays. Either way the text can be checked and corrected before it's saved.
 */
@Component({
  selector: 'app-edit-lyrics-dialog',
  imports: [FaIconComponent, LyricsSync],
  templateUrl: './edit-lyrics-dialog.html',
  styleUrl: './edit-lyrics-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditLyricsDialog {
  protected readonly track = inject<Track>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  private readonly editor = inject(LyricsEditor);
  private readonly field = viewChild<ElementRef<HTMLTextAreaElement>>('field');

  protected readonly current = apiResource({ stream: () => this.editor.load(this.track) });
  /** The lyrics the song has, as text ('' for none). */
  private readonly saved = computed(() => {
    const lyrics = this.current.hasValue() ? this.current.value() : null;
    return lyrics ? formatLyrics(lyrics) : '';
  });

  protected readonly text = linkedSignal(() => this.saved());
  protected readonly parsed = computed(() => parseLyrics(this.text()));
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly finding = signal(false);
  /** What came of looking the lyrics up, until the text changes. */
  protected readonly search = signal<string | null>(null);
  /** The text before lyrics were found or synced, or `null` if there wasn't any. */
  protected readonly replaced = signal<string | null>(null);

  protected readonly syncing = signal(false);
  /** What's sung. Gaps between verses don't have a time. */
  protected readonly words = computed(() => this.parsed().lines.flatMap(({ text }) => text || []));
  protected readonly canSync = computed(() => !this.parsed().problem && this.words().length > 0);

  /** The field was emptied: saving takes the lyrics away. */
  protected readonly removes = computed(() => !!this.saved() && !this.parsed().lines.length);
  protected readonly canSave = computed(
    () => !this.saving() && !this.parsed().problem && (this.removes() || this.parsed().lines.length > 0),
  );

  protected readonly summary = computed(() => {
    const { lines, synced } = this.parsed();
    const count = lines.filter((line) => line.text).length;
    return count ? `${count} ${count === 1 ? 'line' : 'lines'}, ${synced ? 'synced to the song' : 'not synced'}` : '';
  });

  constructor() {
    // The field is only there once the lyrics loaded, too late for the dialog's own initial focus.
    effect(() => this.field()?.nativeElement.focus());
  }

  protected write(text: string): void {
    this.text.set(text);
    this.search.set(null);
    this.replaced.set(null);
  }

  protected find(): void {
    this.finding.set(true);
    this.search.set(null);
    this.editor.find(this.track).subscribe({
      next: (lyrics) => {
        this.finding.set(false);
        if (!lyrics) {
          this.search.set('Nobody has added lyrics of this song yet.');
          return;
        }
        this.replace(formatLyrics(lyrics));
        this.search.set(`Found on ${lyrics.provider}: ${this.summary()}`);
      },
      error: (error: ApiError) => {
        this.finding.set(false);
        this.search.set(findErrorMessage(error));
      },
    });
  }

  protected useTimes(lines: LyricsLine[]): void {
    this.syncing.set(false);
    this.replace(formatLyrics({ synced: true, lines }));
  }

  protected undo(): void {
    this.write(this.replaced() ?? '');
  }

  private replace(text: string): void {
    const before = this.text();
    this.write(text);
    this.replaced.set(before.trim() && before !== text ? before : null);
  }

  protected save(event: Event): void {
    event.preventDefault();
    if (!this.canSave()) {
      return;
    }
    if (this.text() === this.saved()) {
      this.ref.close(false);
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    const request = this.removes()
      ? this.editor.remove(this.track)
      : this.editor.save(this.track, this.parsed().lines);
    request.subscribe({
      next: () => this.ref.close(true),
      error: (error: ApiError) => {
        this.saving.set(false);
        this.error.set(errorMessage(error));
      },
    });
  }
}

function findErrorMessage(error: ApiError): string {
  return error.isNetworkError || error.has('Track.NotOwned') || error.has('Track.NotFound')
    ? errorMessage(error)
    : "Couldn't look up the lyrics right now. Try again later.";
}

function errorMessage(error: ApiError): string {
  if (error.isNetworkError) {
    return "Couldn't reach Stopify. Check your connection.";
  }
  if (error.status === 403 || error.has('Track.NotOwned')) {
    return "Only the song's owner can change its lyrics.";
  }
  if (error.has('Track.NotFound')) {
    return 'This song was removed.';
  }
  return error.has('Validation') ? error.message : "Couldn't save the lyrics. Try again.";
}
