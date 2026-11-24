import { AlbumImportStatus, ImportBatchStatus, ImportFailureStage, ImportItemStatus } from '@data/api/ingestion.dtos';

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
  publish_failed: "Couldn't publish",
  skipped: 'Skipped',
};

/** What the song was doing when it failed, and what the uploader can do about it. */
export const FAILURE_STAGES: Record<ImportFailureStage, { label: string; hint: string }> = {
  download: {
    label: 'Downloading from YouTube',
    hint: 'Check that the video plays on YouTube without signing in, then retry.',
  },
  artist: {
    label: 'Creating the artist',
    hint: 'Retry. If it fails again, the artist name was refused: upload the song again with a different name.',
  },
  album: {
    label: 'Preparing the album',
    hint: 'Retry. If it fails again, upload the songs again with different album details.',
  },
  track: {
    label: 'Creating the song',
    hint: "Stopify refused the song's details. A retry sends the same details, so upload the song again with them fixed.",
  },
  audio_upload: {
    label: 'Storing the audio',
    hint: 'Retry: the song is downloaded again if needed.',
  },
  audio_link: {
    label: 'Attaching the audio to the song',
    hint: 'Retry. If it fails again, the audio file itself may be the problem.',
  },
  conversion: {
    label: 'Converting the audio for streaming',
    hint: 'Retry. If it fails again, the audio file may be damaged.',
  },
  unexpected: {
    label: 'Processing the song',
    hint: 'Retry. If it keeps failing, the details below help find the cause.',
  },
};

/** Batches that still change on their own; their pages keep listening. */
export function isBatchActive(status: ImportBatchStatus): boolean {
  return status === 'queued' || status === 'running';
}

/** Songs still being worked on. */
export function isItemActive(status: ImportItemStatus): boolean {
  return status !== 'ready' && status !== 'failed' && status !== 'skipped';
}
