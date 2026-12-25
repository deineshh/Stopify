import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Connection } from './connection';
import { connectionInterceptor } from './connection.interceptor';
import { fakeConnection } from '../../testing/connection.fake';

describe('connectionInterceptor', () => {
  function setup() {
    const { connection, provider } = fakeConnection();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([connectionInterceptor])), provideHttpClientTesting(), provider],
    });
    TestBed.inject(Connection);
    return { connection, client: TestBed.inject(HttpClient), http: TestBed.inject(HttpTestingController) };
  }

  afterEach(() => vi.useRealTimers());

  it('says when the API cannot be reached, and when it can', () => {
    const { connection, client, http } = setup();
    const failed = vi.fn();
    client.get('/api/v1/albums').subscribe({ error: failed });
    http.expectOne('/api/v1/albums').error(new ProgressEvent('error'));
    expect(failed).toHaveBeenCalled();
    expect(connection.lost).toHaveBeenCalledTimes(1);

    client.get('/api/v1/albums').subscribe({ error: failed });
    http.expectOne('/api/v1/albums').flush(null, { status: 504, statusText: 'Gateway Timeout' });
    expect(connection.lost).toHaveBeenCalledTimes(2);
    expect(connection.reached).not.toHaveBeenCalled();

    // A refusal is an answer too.
    client.get('/api/v1/albums').subscribe({ error: failed });
    http.expectOne('/api/v1/albums').flush(null, { status: 404, statusText: 'Not Found' });
    client.get('/api/v1/albums').subscribe();
    http.expectOne('/api/v1/albums').flush([]);
    expect(connection.reached).toHaveBeenCalledTimes(2);
  });

  it('gives up on a request that hangs, but not on an upload', () => {
    vi.useFakeTimers();
    const { connection, client, http } = setup();
    const failed = vi.fn();
    client.get('/api/v1/albums').subscribe({ error: failed });
    client.post('/api/v1/media/images', new FormData()).subscribe({ error: failed });
    vi.advanceTimersByTime(15_000);
    expect(failed).toHaveBeenCalledTimes(1);
    expect(failed).toHaveBeenCalledWith(expect.objectContaining({ status: 0 }));
    expect(connection.lost).toHaveBeenCalledTimes(1);
    expect(http.expectOne('/api/v1/albums').cancelled).toBe(true);
    http.expectOne('/api/v1/media/images').flush(null);
  });

  it('only cares about the API', () => {
    const { connection, client, http } = setup();
    client.get('/images/a/image.webp').subscribe({ error: () => undefined });
    http.expectOne('/images/a/image.webp').error(new ProgressEvent('error'));
    expect(connection.lost).not.toHaveBeenCalled();
  });
});
