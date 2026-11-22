import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import {
  Subscription,
  catchError,
  debounceTime,
  filter,
  interval,
  merge,
  mergeMap,
  of,
  switchMap,
  takeWhile,
  throwError,
} from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { IngestionSignals } from '@core/ingestion/ingestion-signals';
import { IMPORT_MAX_SONGS, IngestionApi } from '@data/api/ingestion-api';
import { ImportPreviewDto, ImportPreviewErrorDto } from '@data/api/ingestion.dtos';
import { ImportDraft } from '@data/services/import-draft.service';
import { ImportReferences } from './import-references/import-references';
import { ImportSongTable } from './import-song-table/import-song-table';

type UploadStep = 'source' | 'reading' | 'review';

/** youtube.com, m.youtube.com, music.youtube.com and youtu.be links; the API checks them properly. */
const YOUTUBE_LINK = /^https?:\/\/(?:[\w-]+\.)?(?:youtube\.com|youtu\.be)\//i;
/** Fallback while the ingestion hub is unreachable. */
const POLL_INTERVAL_MS = 3_000;

/**
 * "Upload music": paste YouTube links, check what was read, then save the import.
 *
 * 1. **source**: video links one per line, or one playlist link.
 * 2. **reading**: the API reads the links in the background (`ImportPreviewJob`); the page waits
 *    for `ImportPreviewUpdated` on the hub, polling while the hub is down.
 * 3. **review**: every artist and album must be an existing one or a new one, and every song's
 *    details can be changed. Saving queues the import and opens its progress page.
 */
@Component({
  selector: 'app-upload-page',
  imports: [RouterLink, FaIconComponent, ImportReferences, ImportSongTable],
  templateUrl: './upload-page.html',
  styleUrl: './upload-page.scss',
  providers: [ImportDraft],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UploadPage {
  private readonly api = inject(IngestionApi);
  private readonly signals = inject(IngestionSignals);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly draft = inject(ImportDraft);

  protected readonly step = signal<UploadStep>('source');
  protected readonly linksText = signal('');
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  /** Songs read so far while reading. */
  protected readonly readCount = signal(0);
  protected readonly readErrors = signal<ImportPreviewErrorDto[]>([]);
  /** Shown under Save once the user tried to save with problems left. */
  protected readonly showProblems = signal(false);

  protected readonly links = computed(() =>
    this.linksText()
      .split(/\r?\n/)
      .map((line) => line.trim())
      .filter((line) => line.length > 0),
  );
  protected readonly invalidLinks = computed(() => this.links().filter((link) => !YOUTUBE_LINK.test(link)));
  protected readonly maxSongs = IMPORT_MAX_SONGS;

  private reading?: Subscription;

  constructor() {
    // Names typed in the song table (or a new album's artists) are matched once typing stops.
    toObservable(computed(() => [this.draft.artists(), this.draft.albums()]))
      .pipe(
        debounceTime(400),
        filter(() => this.step() === 'review'),
        mergeMap(() => this.draft.checkNewNames().pipe(catchError(() => of(undefined)))),
        takeUntilDestroyed(),
      )
      .subscribe();
  }

  protected read(): void {
    const links = this.links();
    if (links.length === 0) {
      this.error.set('Paste at least one YouTube link.');
      return;
    }
    if (this.invalidLinks().length > 0) {
      this.error.set(`This isn't a YouTube link: ${this.invalidLinks()[0]}`);
      return;
    }
    this.error.set(null);
    this.pending.set(true);
    this.api.startPreview(links).subscribe({
      next: (previewId) => {
        this.pending.set(false);
        this.readCount.set(0);
        this.readErrors.set([]);
        this.step.set('reading');
        this.waitForPreview(previewId);
      },
      error: (error: unknown) => {
        this.pending.set(false);
        this.error.set(toApiError(error).message);
      },
    });
  }

  /** Back to the links; whatever was read is thrown away. */
  protected backToLinks(): void {
    this.reading?.unsubscribe();
    this.showProblems.set(false);
    this.error.set(null);
    this.step.set('source');
  }

  protected save(): void {
    if (!this.draft.canSave()) {
      this.showProblems.set(true);
      return;
    }
    this.error.set(null);
    this.pending.set(true);
    this.api.create(this.draft.toRequest()).subscribe({
      next: (batchId) => void this.router.navigate(['/uploads', batchId]),
      error: (error: unknown) => {
        this.pending.set(false);
        const apiError = toApiError(error);
        this.error.set(apiError.errors.length > 1 ? apiError.errors.map((e) => e.description).join(' ') : apiError.message);
      },
    });
  }

  private waitForPreview(previewId: string): void {
    this.reading?.unsubscribe();
    this.reading = merge(
      of(null),
      this.signals.previewUpdated.pipe(filter((id) => id === previewId)),
      interval(POLL_INTERVAL_MS).pipe(filter(() => !this.signals.isConnected)),
    )
      .pipe(
        // A failed read is retried on the next signal; only a preview that expired ends the wait.
        switchMap(() =>
          this.api
            .preview(previewId)
            .pipe(catchError((error: unknown) => (toApiError(error).status === 404 ? throwError(() => error) : of(null)))),
        ),
        filter((preview): preview is ImportPreviewDto => preview !== null),
        takeWhile((preview) => preview.status !== 'ready', true),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (preview) => {
          this.readCount.set(preview.items.length);
          this.readErrors.set(preview.errors);
          if (preview.status === 'ready') {
            this.showPreview(preview);
          }
        },
        error: () => {
          this.step.set('source');
          this.error.set('Reading the links took too long and was stopped. Try again.');
        },
      });
  }

  private showPreview(preview: ImportPreviewDto): void {
    if (preview.items.length === 0) {
      this.step.set('source');
      this.error.set(preview.errors[0]?.message ?? 'No songs were found behind these links.');
      return;
    }
    this.draft.load(preview);
    this.showProblems.set(false);
    this.step.set('review');
  }
}
