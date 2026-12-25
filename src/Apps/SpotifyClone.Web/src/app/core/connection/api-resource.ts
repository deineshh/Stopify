import { ResourceRef, inject } from '@angular/core';
import { RxResourceOptions, rxResource } from '@angular/core/rxjs-interop';
import { MonoTypeOperatorFunction, retry, throwError } from 'rxjs';
import { toApiError } from '../api/api-error';
import { Connection } from './connection';

/**
 * `rxResource` for what comes from the API. What can't be loaded because there's no connection
 * isn't an error: it stays loading, and is there as soon as there's a connection again.
 */
export function apiResource<T, R>(options: RxResourceOptions<T, R>): ResourceRef<T | undefined> {
  const connection = inject(Connection);
  return rxResource({ ...options, stream: (params) => options.stream(params).pipe(waitForConnection(connection)) });
}

/** Makes a request again once there's a connection, if it failed because there was none. */
export function waitForConnection<T>(connection: Connection): MonoTypeOperatorFunction<T> {
  return retry({
    delay: (error: unknown) =>
      toApiError(error).isNetworkError && !connection.online() ? connection.whenOnline() : throwError(() => error),
  });
}
