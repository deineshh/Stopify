import { AlbumImportStatus, ImportBatchStatus, ImportItemStatus } from '@data/api/ingestion.dtos';

/** Words for the statuses the API reports, shared by the uploads list and the upload page. */
export const BATCH_STATUS_LABELS: Record<ImportBatchStatus, string> = {
  queued: 'Waiting to start',
  running: 'Uploading',
  awaiting_publish: 'Needs your decision',
  completed: 'Done',
  cancelled: 'Cancelled',
};

export const ITEM_STATUS_LABELS: Record<ImportItemStatus, string> = {
  queued: 'Waiting',
  downloaded: 'Downloaded',
  track_created: 'Uploading audio',
  converting: 'Converting',
  ready: 'Ready',
  failed: 'Failed',
  skipped: 'Skipped',
};

export const ALBUM_STATUS_LABELS: Record<AlbumImportStatus, string> = {
  pending: 'Waiting for its songs',
  ready: 'Ready to publish',
  published: 'Published',
  left_unpublished: 'Not published: some songs failed',
  skipped: 'Skipped',
};

/** Batches that still change on their own; their pages keep listening. */
export function isBatchActive(status: ImportBatchStatus): boolean {
  return status === 'queued' || status === 'running';
}

/** Songs still being worked on. */
export function isItemActive(status: ImportItemStatus): boolean {
  return status !== 'ready' && status !== 'failed' && status !== 'skipped';
}
