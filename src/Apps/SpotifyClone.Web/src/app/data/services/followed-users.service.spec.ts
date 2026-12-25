import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { ToastService } from '@core/notifications/toast.service';
import { FollowedUsers } from './followed-users.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { provideTestDefaults } from '../../testing/test-providers';

describe('FollowedUsers', () => {
  async function setup(signedIn = true) {
    const auth = mockAuthStore(signedIn ? 'authenticated' : 'anonymous');
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const followed = TestBed.inject(FollowedUsers);
    const toast = vi.spyOn(TestBed.inject(ToastService), 'show');
    const settle = async (ids: string[] = []) => {
      TestBed.tick();
      http
        .match((req) => req.url === '/api/v1/users/u1/following')
        .forEach((req) =>
          req.flush(ids.map((id) => ({ user: { id, displayName: id, avatar: null }, followedAtUtc: '2026-12-25T10:00:00Z' }))),
        );
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
    };
    return { http, followed, toast, settle };
  }

  it('knows who the user follows', async () => {
    const { followed, settle } = await setup();
    await settle(['u2']);
    expect(followed.has('u2')).toBe(true);
    expect(followed.has('u3')).toBe(false);
  });

  it('follows and stops following, and tells when it is done', async () => {
    const { http, followed, toast, settle } = await setup();
    const changed: string[] = [];
    followed.changed.subscribe((id) => changed.push(id));
    await settle();

    followed.toggle({ id: 'u2' });
    expect(followed.has('u2')).toBe(true);
    expect(changed).toEqual([]);
    const follow = http.expectOne('/api/v1/me/following/users/u2');
    expect(follow.request.method).toBe('PUT');
    follow.flush(null);
    expect(changed).toEqual(['u2']);
    expect(toast).toHaveBeenLastCalledWith("You're following them now.");
    await settle(['u2']);

    followed.toggle({ id: 'u2' });
    const unfollow = http.expectOne('/api/v1/me/following/users/u2');
    expect(unfollow.request.method).toBe('DELETE');
    unfollow.flush(null, { status: 500, statusText: 'Error' });
    expect(followed.has('u2')).toBe(true);
    expect(toast).toHaveBeenLastCalledWith("Couldn't change who you follow. Try again.");
  });

  it('sends guests to log in', async () => {
    const { http, followed } = await setup(false);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    followed.toggle({ id: 'u2' });
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.anything());
    http.expectNone('/api/v1/me/following/users/u2');
  });
});
