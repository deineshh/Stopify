import { MonoTypeOperatorFunction, catchError, of, throwError } from 'rxjs';
import { toApiError } from './api-error';

/**
 * For a part that a page can do without: `fallback` if the API can't give it. Not when the API
 * can't be reached at all: then there's no page yet either (see `apiResource`).
 */
export function orElse<T>(fallback: T): MonoTypeOperatorFunction<T> {
  return catchError((error: unknown) => (toApiError(error).isNetworkError ? throwError(() => error) : of(fallback)));
}
