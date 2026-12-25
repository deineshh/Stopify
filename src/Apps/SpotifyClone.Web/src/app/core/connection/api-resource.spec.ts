import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { defer, of, throwError } from 'rxjs';
import { apiResource } from './api-resource';
import { fakeConnection } from '../../testing/connection.fake';

describe('apiResource', () => {
  function setup(answers: (string | number)[]) {
    const { online, provider } = fakeConnection();
    TestBed.configureTestingModule({ providers: [provider] });
    const load = vi.fn(() => {
      const answer = answers.shift()!;
      if (typeof answer === 'string') {
        return of(answer);
      }
      online.set(answer === 500); // The interceptor does that.
      return throwError(() => new HttpErrorResponse({ status: answer }));
    });
    const resource = TestBed.runInInjectionContext(() => apiResource({ stream: () => defer(load) }));
    return { online, load, resource };
  }

  it('loads as soon as there is a connection', async () => {
    const { online, load, resource } = setup([0, 504, 'songs']);
    TestBed.tick();
    expect(resource.isLoading()).toBe(true);
    expect(resource.error()).toBeUndefined();
    expect(load).toHaveBeenCalledTimes(1);

    // Lost again right away.
    online.set(true);
    TestBed.tick();
    expect(load).toHaveBeenCalledTimes(2);
    TestBed.tick();
    expect(resource.isLoading()).toBe(true);

    online.set(true);
    TestBed.tick();
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.value()).toBe('songs');
  });

  it('fails with the errors of the API', async () => {
    const { resource } = setup([500]);
    TestBed.tick();
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.error()).toBeTruthy();
  });
});
