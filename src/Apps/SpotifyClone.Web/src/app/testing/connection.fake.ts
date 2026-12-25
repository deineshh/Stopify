import { signal } from '@angular/core';
import { filter, map, take } from 'rxjs';
import { toObservable } from '@angular/core/rxjs-interop';
import { TestBed } from '@angular/core/testing';
import { Connection } from '@core/connection/connection';

/** A connection that comes and goes as the test says: `online.set(false)`. */
export function fakeConnection(isOnline = true) {
  const online = signal(isOnline);
  const connection = {
    online,
    lost: vi.fn(() => online.set(false)),
    reached: vi.fn(() => online.set(true)),
    whenOnline: () =>
      TestBed.runInInjectionContext(() => toObservable(online)).pipe(
        filter((now) => now),
        take(1),
        map(() => undefined),
      ),
  };
  return { online, connection, provider: { provide: Connection, useValue: connection } };
}
