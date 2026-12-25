import { HttpErrorResponse, HttpEventType, HttpInterceptorFn } from '@angular/common/http';
import { PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { tap, throwError, timeout } from 'rxjs';
import { toApiError } from '../api/api-error';
import { API_BASE_URL, isApiRequest } from '../api/api.config';
import { Connection } from './connection';

/** With a weak signal a request can hang for minutes: after this long it counts as not reachable. */
const MAX_WAIT_MS = 15_000;

/** Tells `Connection` whether the API can be reached. */
export const connectionInterceptor: HttpInterceptorFn = (request, next) => {
  if (!isPlatformBrowser(inject(PLATFORM_ID)) || !isApiRequest(request.url, inject(API_BASE_URL))) {
    return next(request);
  }
  const connection = inject(Connection);
  const response = next(request);
  // An upload takes as long as it takes.
  const answer =
    request.body instanceof FormData
      ? response
      : response.pipe(
          timeout({
            each: MAX_WAIT_MS,
            with: () => throwError(() => new HttpErrorResponse({ status: 0, statusText: 'Timeout', url: request.url })),
          }),
        );
  return answer.pipe(
    tap({
      next: (event) => {
        if (event.type === HttpEventType.Response) {
          connection.reached();
        }
      },
      error: (error: unknown) => {
        const { status, isNetworkError } = toApiError(error);
        if (isNetworkError) {
          connection.lost();
        } else if (status > 0) {
          connection.reached();
        }
      },
    }),
  );
};
