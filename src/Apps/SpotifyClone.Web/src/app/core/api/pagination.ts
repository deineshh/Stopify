import { EMPTY, Observable, expand, forkJoin, map, of, reduce } from 'rxjs';
import { HttpHeaders } from '@angular/common/http';

/** One page of a list endpoint. Items come in the body, paging info in the `X-Pagination` header. */
export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  totalCount: number;
}

export interface PageRequest {
  page?: number;
  /** The API caps this at 50. */
  pageSize?: number;
}

/** The query parameters of a {@link PageRequest}: only the ones that are set. */
export function pageParams({ page, pageSize }: PageRequest): Record<string, number> {
  return { ...(page !== undefined && { page }), ...(pageSize !== undefined && { pageSize }) };
}

/** Builds a {@link Page} from a list response, tolerating a missing or malformed header. */
export function toPage<T>(items: T[] | null, headers: HttpHeaders, request: PageRequest = {}): Page<T> {
  const list = items ?? [];
  const fallback: Omit<Page<T>, 'items'> = {
    page: request.page ?? 1,
    pageSize: request.pageSize ?? list.length,
    hasNextPage: false,
    hasPreviousPage: (request.page ?? 1) > 1,
    totalCount: list.length,
  };
  const raw = headers.get('X-Pagination');
  if (!raw) {
    return { items: list, ...fallback };
  }
  try {
    const parsed = JSON.parse(raw) as Partial<Omit<Page<T>, 'items'>>;
    return { items: list, ...fallback, ...parsed };
  } catch {
    return { items: list, ...fallback };
  }
}

/** Safety stop for {@link fetchAllPages}: 20 pages of 50 is far more than any lookup list holds. */
const MAX_PAGES = 20;

/**
 * Every item of a list endpoint, fetched page by page (the API caps a page at 50).
 * For short lists the UI needs whole, like genres and moods.
 */
export function fetchAllPages<T>(fetch: (request: PageRequest) => Observable<Page<T>>, pageSize = 50): Observable<T[]> {
  return fetch({ page: 1, pageSize }).pipe(
    expand((page) =>
      page.hasNextPage && page.page < MAX_PAGES ? fetch({ page: page.page + 1, pageSize }) : EMPTY,
    ),
    reduce<Page<T>, T[]>((items, page) => [...items, ...page.items], []),
  );
}

/** Looks up any number of ids with an endpoint that takes at most `size` at a time. */
export function fetchByIds<T>(ids: readonly string[], size: number, fetch: (ids: string[]) => Observable<T[]>): Observable<T[]> {
  if (!ids.length) {
    return of([]);
  }
  const batches = Array.from({ length: Math.ceil(ids.length / size) }, (_, i) => ids.slice(i * size, (i + 1) * size));
  return forkJoin(batches.map((batch) => fetch(batch))).pipe(map((results) => results.flat()));
}
