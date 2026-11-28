// Shapes of the Ingestion endpoints (`api/v1/imports`), as the API returns them.

/** `ImportPreviewDetails.Reading` / `.Ready` on the API. */
export type ImportPreviewStatus = 'reading' | 'ready';

/** Green, yellow and red in the resolution panel (`ImportNameMatch`). */
export type ImportNameMatch = 'matched' | 'close' | 'missing';

export type CatalogAlbumStatus = 'draft' | 'ready_to_publish' | 'published';

export type ImportBatchStatus = 'queued' | 'running' | 'awaiting_publish' | 'completed' | 'cancelled';

export type ImportItemStatus =
  | 'queued'
  | 'downloaded'
  | 'track_created'
  | 'converting'
  | 'ready'
  | 'failed'
  | 'skipped';

/** Where in the upload a song failed (`ImportFailureStage` on the API). */
export type ImportFailureStage =
  | 'download'
  | 'artist'
  | 'album'
  | 'track'
  | 'audio_upload'
  | 'audio_link'
  | 'conversion'
  | 'unexpected';

export type AlbumImportStatus = 'pending' | 'ready' | 'published' | 'left_unpublished' | 'publish_failed' | 'skipped';

export interface StartImportPreviewResponse {
  previewId: string;
}

export interface PreviousImportDto {
  externalId: string;
  batchId: string;
  trackId: string | null;
  importedAtUtc: string;
}

export interface ImportPreviewItemDto {
  provider: string;
  externalId: string;
  url: string;
  order: number;
  title: string;
  mainArtists: string[];
  featuredArtists: string[];
  albumTitle: string;
  releaseDate: string | null;
  durationSeconds: number | null;
  thumbnailUrl: string | null;
  previousImport: PreviousImportDto | null;
}

export interface ImportPreviewErrorDto {
  url: string;
  message: string;
}

export interface ImportArtistOptionDto {
  id: string;
  name: string;
  /** Creators can only use their own artists as main artists; anyone can be featured. */
  canUseAsMainArtist: boolean;
}

export interface ImportAlbumOptionDto {
  id: string;
  title: string;
  status: CatalogAlbumStatus;
  hasCover: boolean;
  /** False for albums the user may not add songs to. */
  canUse: boolean;
  mainArtistNames: string[];
}

export interface ImportArtistNameResolutionDto {
  name: string;
  match: ImportNameMatch;
  candidates: ImportArtistOptionDto[];
}

export interface ImportAlbumTitleResolutionDto {
  title: string;
  match: ImportNameMatch;
  candidates: ImportAlbumOptionDto[];
}

export interface ImportReferenceResolutionsDto {
  artists: ImportArtistNameResolutionDto[];
  albums: ImportAlbumTitleResolutionDto[];
}

export interface ImportPreviewDto {
  previewId: string;
  requestedBy: string;
  status: ImportPreviewStatus;
  items: ImportPreviewItemDto[];
  errors: ImportPreviewErrorDto[];
  resolutions: ImportReferenceResolutionsDto | null;
}

export interface ImportArtistRequest {
  key: string;
  existingArtistId?: string;
  name: string;
}

export interface ImportAlbumRequest {
  key: string;
  existingAlbumId?: string;
  title: string;
  newMainArtistKeys?: string[];
  coverImageId?: string;
  coverSourceUrl?: string;
}

export interface ImportItemRequest {
  provider: string;
  externalId: string;
  title: string;
  mainArtistKeys: string[];
  featuredArtistKeys: string[];
  albumKey: string;
  isExplicit: boolean;
  genreIds: string[];
  moodIds: string[];
}

export interface CreateImportBatchRequest {
  artists: ImportArtistRequest[];
  albums: ImportAlbumRequest[];
  /** Songs in the order they get on their albums. */
  items: ImportItemRequest[];
}

export interface CreateImportBatchResponse {
  batchId: string;
}

export interface ImportBatchSummaryDto {
  id: string;
  status: ImportBatchStatus;
  createdAtUtc: string;
  completedAtUtc: string | null;
  songCount: number;
  readyCount: number;
  failedCount: number;
  albumTitles: string[];
}

export interface ImportBatchAlbumSummaryDto {
  key: string;
  title: string;
  albumId: string | null;
  isNew: boolean;
  status: AlbumImportStatus;
  /** Why Catalog refused to publish the album, when status is `publish_failed`. */
  publishErrors: ImportFailureErrorDto[];
}

export interface ImportBatchItemSummaryDto {
  id: string;
  position: number;
  title: string;
  albumKey: string;
  provider: string;
  externalId: string;
  status: ImportItemStatus;
  /** One sentence for the user. */
  failureReason: string | null;
  /** Null for songs that failed before stages were recorded. */
  failureStage: ImportFailureStage | null;
  /** The errors behind the failure, as the module that refused reported them. */
  failureErrors: ImportFailureErrorDto[];
  /** How many times the song was retried. */
  attempts: number;
  trackId: string | null;
}

export interface ImportFailureErrorDto {
  code: string;
  message: string;
}

export interface ImportBatchDetailsDto {
  id: string;
  requestedBy: string;
  status: ImportBatchStatus;
  publishAnywayRequested: boolean;
  createdAtUtc: string;
  completedAtUtc: string | null;
  albums: ImportBatchAlbumSummaryDto[];
  items: ImportBatchItemSummaryDto[];
}
