import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { apiResource } from '@core/connection/api-resource';
import { IngestionSignals } from '@core/ingestion/ingestion-signals';
import { IngestionApi } from '@data/api/ingestion-api';
import { PageState } from '@shared/ui/page-state/page-state';
import { BATCH_STATUS_LABELS } from './import-status';

const PAGE_SIZE = 50;

/** "Your uploads": every import the user started, newest first. */
@Component({
  selector: 'app-uploads-page',
  imports: [DatePipe, RouterLink, FaIconComponent, PageState],
  templateUrl: './uploads-page.html',
  styleUrl: './uploads.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'uploads-page' },
})
export class UploadsPage {
  private readonly api = inject(IngestionApi);

  protected readonly batches = apiResource({
    stream: () => this.api.batches({ pageSize: PAGE_SIZE }),
  });
  protected readonly statusLabels = BATCH_STATUS_LABELS;

  constructor() {
    inject(IngestionSignals)
      .batchUpdated.pipe(takeUntilDestroyed())
      .subscribe(() => this.batches.reload());
  }
}
