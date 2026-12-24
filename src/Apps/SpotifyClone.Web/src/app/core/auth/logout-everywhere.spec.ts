import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { throwError } from 'rxjs';
import { ApiError } from '../api/api-error';
import { ToastService } from '../notifications/toast.service';
import { PlaybackSignals } from '../playback/playback-signals';
import { LogoutEverywhere } from './logout-everywhere';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { provideTestDefaults } from '../../testing/test-providers';

describe('LogoutEverywhere', () => {
  function setup() {
    const auth = mockAuthStore('authenticated');
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    return { everywhere: TestBed.inject(LogoutEverywhere), toast: TestBed.inject(ToastService), auth: auth.mock, navigate };
  }

  it('logs out here too and goes home', () => {
    const { everywhere, toast, auth, navigate } = setup();
    everywhere.run().subscribe();
    expect(auth.logoutEverywhere).toHaveBeenCalled();
    expect(toast.current()?.text).toBe('You have been logged out on all your devices.');
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('stays when it fails', () => {
    const { everywhere, toast, auth, navigate } = setup();
    auth.logoutEverywhere.mockReturnValue(throwError(() => new ApiError(500, 'Error', 'Error')));
    const failed = vi.fn();
    everywhere.run().subscribe({ error: failed });
    expect(failed).toHaveBeenCalled();
    expect(toast.current()).toBeNull();
    expect(navigate).not.toHaveBeenCalled();
  });

  it('logs out when another device did it', () => {
    const { everywhere, auth, navigate } = setup();
    everywhere.watch();
    TestBed.inject(PlaybackSignals).loggedOut.next();
    expect(auth.clearSession).toHaveBeenCalled();
    expect(auth.logoutEverywhere).not.toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/');
  });
});
