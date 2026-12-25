import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { PageState } from './page-state';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { fakeConnection } from '../../../testing/connection.fake';
import { provideTestDefaults } from '../../../testing/test-providers';

describe('PageState', () => {
  function create(inputs: Record<string, unknown>, { online = true } = {}) {
    const connection = fakeConnection(online);
    TestBed.configureTestingModule({
      providers: [...provideTestDefaults(), connection.provider, mockAuthStore('authenticated').provider],
    });
    const fixture = TestBed.createComponent(PageState);
    Object.entries(inputs).forEach(([name, value]) => fixture.componentRef.setInput(name, value));
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement, online: connection.online };
  }

  it("says that there's no connection, and shows the skeleton again once there is", () => {
    const { fixture, el, online } = create({ loading: true }, { online: false });
    expect(el.querySelector('.page-state__title')?.textContent).toBe("You're offline");
    expect(el.querySelector('a')?.getAttribute('href')).toBe('/collection?filter=downloaded');

    online.set(true);
    fixture.detectChanges();
    expect(el.querySelector('.page-state__title')).toBeNull();
    expect(el.querySelector('.page-state__skeleton')).toBeTruthy();
  });

  it('tells something that is not there from an error, which can be retried', () => {
    const { el } = create({ thing: 'album', error: new HttpErrorResponse({ status: 404 }) });
    expect(el.querySelector('.page-state__title')?.textContent).toBe("Couldn't find that album");
    TestBed.resetTestingModule();

    const failed = create({ error: new HttpErrorResponse({ status: 500 }) });
    const retry = vi.fn();
    failed.fixture.componentInstance.retry.subscribe(retry);
    failed.el.querySelector('button')!.click();
    expect(retry).toHaveBeenCalled();
  });
});
