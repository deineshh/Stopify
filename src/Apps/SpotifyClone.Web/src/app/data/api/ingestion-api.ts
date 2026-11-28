import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { injectApiUrl } from '@core/api/api.config';
import { Page, PageRequest, toPage } from '@core/api/pagination';
import {
  CreateImportBatchRequest,
  ImportAlbumOptionDto,
  ImportArtistOptionDto,
  ImportBatchDetailsDto,
  ImportBatchSummaryDto,
  ImportPreviewDto,
  ImportReferenceResolutionsDto,
} from './ingestion.dtos';

/** Limits from the Ingestion module (ImportBatchRules), checked here so the form can block Save. */
export const IMPORT_MAX_SONGS = 100;
export const IMPORT_TRACK_TITLE_MAX_LENGTH = 128;
export const IMPORT_ALBUM_TITLE_MAX_LENGTH = 25;
export const IMPORT_ARTIST_NAME_MAX_LENGTH = 30;

/**
 * Typed client for `api/v1/imports` (creators and admins only).
 * The preview is read in the background: start it, then wait for `ImportPreviewUpdated` on the
 * ingestion hub (see `IngestionSignals`) and fetch it again.
 */
@Injectable({ providedIn: 'root' })
export class IngestionApi {
  private readonly http = inject(HttpClient);
  private readonly url = injectApiUrl();

  /** Starts reading YouTube video or playlist links and returns the preview's id. */
  startPreview(urls: readonly string[]): Observable<string> {
    return this.http
      .post<{ previewId: string }>(this.url('/imports/previews'), { urls })
      .pipe(map((response) => response.previewId));
  }

  preview(previewId: string): Observable<ImportPreviewDto> {
    return this.http.get<ImportPreviewDto>(this.url(`/imports/previews/${encodeURIComponent(previewId)}`));
  }

  /** Matches artist names and album titles against the catalog (green, yellow or red). */
  resolve(artistNames: readonly string[], albumTitles: readonly string[]): Observable<ImportReferenceResolutionsDto> {
    return this.http.post<ImportReferenceResolutionsDto>(this.url('/imports/resolutions'), { artistNames, albumTitles });
  }

  searchArtists(query: string): Observable<ImportArtistOptionDto[]> {
    return this.http.get<ImportArtistOptionDto[]>(this.url('/imports/lookup/artists'), { params: { query } });
  }

  searchAlbums(query: string): Observable<ImportAlbumOptionDto[]> {
    return this.http.get<ImportAlbumOptionDto[]>(this.url('/imports/lookup/albums'), { params: { query } });
  }

  /** Saves the import and queues it; returns the batch id. */
  create(request: CreateImportBatchRequest): Observable<string> {
    return this.http
      .post<{ batchId: string }>(this.url('/imports'), request)
      .pipe(map((response) => response.batchId));
  }

  batches(page: PageRequest = {}): Observable<Page<ImportBatchSummaryDto>> {
    const params: Record<string, number> = {};
    if (page.page !== undefined) {
      params['page'] = page.page;
    }
    if (page.pageSize !== undefined) {
      params['pageSize'] = page.pageSize;
    }
    return this.http
      .get<ImportBatchSummaryDto[]>(this.url('/imports'), { params, observe: 'response' })
      .pipe(map((response) => toPage(response.body, response.headers, page)));
  }

  batch(batchId: string): Observable<ImportBatchDetailsDto> {
    return this.http.get<ImportBatchDetailsDto>(this.url(`/imports/${encodeURIComponent(batchId)}`));
  }

  retryItem(batchId: string, itemId: string): Observable<void> {
    return this.http.post<void>(
      this.url(`/imports/${encodeURIComponent(batchId)}/items/${encodeURIComponent(itemId)}/retry`),
      null,
    );
  }

  /** Publishes the albums that were left unpublished because some of their songs failed. */
  publishAnyway(batchId: string): Observable<void> {
    return this.http.post<void>(this.url(`/imports/${encodeURIComponent(batchId)}/publish`), null);
  }

  cancel(batchId: string): Observable<void> {
    return this.http.post<void>(this.url(`/imports/${encodeURIComponent(batchId)}/cancel`), null);
  }
}
