import { HttpHeaders } from '@angular/common/http';
import { firstValueFrom, of } from 'rxjs';
import { Page, PageRequest, fetchAllPages, toPage } from './pagination';

describe('toPage', () => {
  it('reads the X-Pagination header', () => {
    const headers = new HttpHeaders({
      'X-Pagination': JSON.stringify({ page: 2, pageSize: 10, hasPreviousPage: true, hasNextPage: true, totalCount: 35 }),
    });
    expect(toPage([1, 2], headers)).toEqual({
      items: [1, 2],
      page: 2,
      pageSize: 10,
      hasPreviousPage: true,
      hasNextPage: true,
      totalCount: 35,
    });
  });

  it('falls back when the header is missing or broken', () => {
    expect(toPage([1], new HttpHeaders(), { page: 1, pageSize: 20 })).toEqual(
      expect.objectContaining({ items: [1], page: 1, pageSize: 20, hasNextPage: false, totalCount: 1 }),
    );
    expect(toPage(null, new HttpHeaders({ 'X-Pagination': '{oops' })).items).toEqual([]);
  });
});

describe('fetchAllPages', () => {
  const page = (n: number, items: string[], hasNextPage: boolean): Page<string> => ({
    items,
    page: n,
    pageSize: 2,
    hasNextPage,
    hasPreviousPage: n > 1,
    totalCount: 5,
  });

  it('follows the pages until the last one', async () => {
    const pages = [page(1, ['a', 'b'], true), page(2, ['c', 'd'], true), page(3, ['e'], false)];
    const requests: PageRequest[] = [];
    const items = await firstValueFrom(
      fetchAllPages((request) => {
        requests.push(request);
        return of(pages[(request.page ?? 1) - 1]);
      }, 2),
    );
    expect(items).toEqual(['a', 'b', 'c', 'd', 'e']);
    expect(requests.map((request) => request.page)).toEqual([1, 2, 3]);
  });

  it('stops after 20 pages even if the API keeps saying there are more', async () => {
    let calls = 0;
    await firstValueFrom(
      fetchAllPages((request) => {
        calls++;
        return of(page(request.page ?? 1, ['x'], true));
      }),
    );
    expect(calls).toBe(20);
  });
});
