import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { PremiumSuccessPage } from './premium-success-page';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { provideTestDefaults } from '../../testing/test-providers';

describe('PremiumSuccessPage', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  function setup() {
    const auth = mockAuthStore('authenticated');
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const fixture = TestBed.createComponent(PremiumSuccessPage);
    const title = () => {
      fixture.detectChanges();
      return (fixture.nativeElement as HTMLElement).querySelector('h1')?.textContent;
    };
    return { auth: auth.mock, title };
  }

  it('gets new tokens until one says Premium', () => {
    const { auth, title } = setup();
    vi.advanceTimersByTime(3000);
    expect(auth.refresh).toHaveBeenCalledTimes(2);
    expect(title()).toBe('Thank you');

    auth.refresh.mockImplementation(() => {
      auth.isPremium.set(true);
      return of('token');
    });
    vi.advanceTimersByTime(60_000);
    expect(auth.refresh).toHaveBeenCalledTimes(3);
    expect(title()).toBe('Welcome to Premium');
  });

  it('stops after a minute', () => {
    const { auth, title } = setup();
    vi.advanceTimersByTime(120_000);
    expect(auth.refresh).toHaveBeenCalledTimes(20);
    expect(title()).toBe('Thank you');
  });
});
