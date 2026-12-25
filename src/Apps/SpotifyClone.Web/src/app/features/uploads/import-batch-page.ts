import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { Observable, filter, interval, merge } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { apiResource } from '@core/connection/api-resource';
import { IngestionSignals } from '@core/ingestion/ingestion-signals';
import { ToastService } from '@core/notifications/toast.service';
import { IngestionApi } from '@data/api/ingestion-api';
import { ImportBatchAlbumSummaryDto, ImportBatchItemSummaryDto } from '@data/api/ingestion.dtos';
import { PageState } from '@shared/ui/page-state/page-state';
import {
  ALBUM_STATUS_LABELS,
  BATCH_STATUS_LABELS,
  FAILURE_STAGES,
  ITEM_STATUS_LABELS,
  isBatchActive,
  isItemActive,
} from './import-status';

/** Fallback while the ingestion hub is unreachable. */
const POLL_INTERVAL_MS = 5_000;

interface AlbumGroup {
  album: ImportBatchAlbumSummaryDto;
  items: ImportBatchItemSummaryDto[];
}

/**
 * One upload's progress, live: every song's status, failed songs can be retried, and albums left
 * unpublished because of failed songs can be published anyway. A failed song says why in one
 * sentence; "See details" shows the step it failed at, what to do, and the errors behind it.
 */
@Component({
  selector: 'app-import-batch-page',
  imports: [DatePipe, RouterLink, FaIconComponent, PageState],
  templateUrl: './import-batch-page.html',
  styleUrl: './uploads.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'uploads-page' },
})
export class ImportBatchPage {
  readonly id = input.required<string>();

  private readonly api = inject(IngestionApi);
  private readonly signals = inject(IngestionSignals);
  private readonly toasts = inject(ToastService);

  protected readonly batch = apiResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.batch(params),
  });

  protected readonly batchLabels = BATCH_STATUS_LABELS;
  protected readonly itemLabels = ITEM_STATUS_LABELS;
  protected readonly albumLabels = ALBUM_STATUS_LABELS;
  protected readonly isItemActive = isItemActive;
  protected readonly failureStages = FAILURE_STAGES;
  /** Failed songs whose details are open. */
  protected readonly expanded = signal<ReadonlySet<string>>(new Set());

  protected readonly failedItems = computed(() =>
    this.batch.hasValue()
      ? this.batch.value().items.filter((item) => item.status === 'failed')
      : [],
  );
  protected readonly allExpanded = computed(() => {
    const failed = this.failedItems().filter((item) => this.hasDetails(item));
    return failed.length > 0 && failed.every((item) => this.expanded().has(item.id));
  });
  /** Id of the song or action being sent, so its button can wait. */
  protected readonly busy = signal<string | null>(null);

  protected readonly groups = computed<AlbumGroup[]>(() => {
    const batch = this.batch.hasValue() ? this.batch.value() : undefined;
    if (!batch) {
      return [];
    }
    return batch.albums.map((album) => ({
      album,
      items: batch.items
        .filter((item) => item.albumKey === album.key)
        .sort((a, b) => a.position - b.position),
    }));
  });

  protected readonly progress = computed(() => {
    const items = this.batch.hasValue() ? this.batch.value().items : [];
    const done = items.filter((item) => !isItemActive(item.status)).length;
    return {
      done,
      total: items.length,
      percent: items.length ? Math.round((done / items.length) * 100) : 0,
    };
  });

  protected readonly isActive = computed(
    () => this.batch.hasValue() && isBatchActive(this.batch.value().status),
  );
  protected readonly publishFailedAlbums = computed(() =>
    this.batch.hasValue()
      ? this.batch.value().albums.filter((album) => album.status === 'publish_failed')
      : [],
  );
  /** Failed songs mean "publish without them"; an album Catalog refused only needs another try. */
  protected readonly decisionText = computed(() => {
    const failedSongs = this.failedItems().length > 0;
    const refused = this.publishFailedAlbums().length;
    if (failedSongs && refused > 0) {
      return "Some songs failed and Stopify couldn't publish some albums. Retry the failed songs, or publish the albums without them.";
    }
    if (refused > 0) {
      return refused === 1
        ? "Every song is ready, but Stopify couldn't publish the album. The reason is below."
        : "Every song is ready, but Stopify couldn't publish some albums. The reasons are below.";
    }
    return "Some songs failed, so their albums weren't published. Retry the failed songs, or publish the albums without them.";
  });
  protected readonly decisionAction = computed(() =>
    this.failedItems().length === 0 && this.publishFailedAlbums().length > 0
      ? 'Try publishing again'
      : 'Publish anyway',
  );

  // Offered again after an earlier "publish anyway": back here means that attempt didn't publish everything.
  protected readonly canPublishAnyway = computed(
    () => this.batch.hasValue() && this.batch.value().status === 'awaiting_publish',
  );

  constructor() {
    merge(
      this.signals.batchUpdated.pipe(filter((id) => id === this.id())),
      interval(POLL_INTERVAL_MS).pipe(filter(() => this.isActive() && !this.signals.isConnected)),
    )
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.batch.reload());
  }

  protected hasDetails(item: ImportBatchItemSummaryDto): boolean {
    return item.failureStage !== null || item.failureErrors.length > 0;
  }

  protected toggleDetails(id: string): void {
    this.expanded.update((open) => {
      const next = new Set(open);
      if (!next.delete(id)) {
        next.add(id);
      }
      return next;
    });
  }

  protected toggleAllDetails(): void {
    this.expanded.set(
      this.allExpanded()
        ? new Set()
        : new Set(
            this.failedItems()
              .filter((item) => this.hasDetails(item))
              .map((item) => item.id),
          ),
    );
  }

  protected retry(item: ImportBatchItemSummaryDto): void {
    this.run(item.id, this.api.retryItem(this.id(), item.id), 'Trying that song again.');
  }

  protected publishAnyway(): void {
    this.run(
      'publish',
      this.api.publishAnyway(this.id()),
      this.failedItems().length > 0
        ? 'Publishing the albums without the failed songs.'
        : 'Publishing the albums again.',
    );
  }

  protected cancel(): void {
    this.run('cancel', this.api.cancel(this.id()), 'Upload cancelled.');
  }

  private run(key: string, request: Observable<void>, done: string): void {
    this.busy.set(key);
    request.subscribe({
      next: () => {
        this.busy.set(null);
        this.toasts.show(done);
        this.batch.reload();
      },
      error: (error: unknown) => {
        this.busy.set(null);
        this.toasts.show(toApiError(error).message);
      },
    });
  }
}
