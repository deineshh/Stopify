import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { PlayerService } from '@data/services/player.service';
import { FriendActivityList } from './friend-activity';
import { mockAuthStore } from '../../../testing/auth-store.mock';
import { TEST_USER } from '../../../testing/auth.fixtures';
import { albumDto, trackDto } from '../../../testing/catalog.fixtures';
import { flushAnyLibrary } from '../../../testing/library.fixtures';
import { provideTestDefaults } from '../../../testing/test-providers';

describe('FriendActivityList', () => {
  afterEach(() => vi.useRealTimers());

  const activity = (name: string, isPlaying: boolean, playedAtUtc: string) => ({
    user: { id: name.toLowerCase(), displayName: name, avatar: null },
    track: trackDto(`t-${name}`, 'a1'),
    playedAtUtc,
    isPlaying,
  });

  async function setup(activities: object[], { follows = ['bea'], sharing = false } = {}) {
    vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'], now: Date.parse('2026-12-25T12:00:00Z') });
    const auth = mockAuthStore('authenticated');
    auth.mock.signIn({ ...TEST_USER, sharesListeningActivity: sharing });
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FriendActivityList);
    fixture.detectChanges();
    const flush = async (list: object[]) => {
      http.expectOne('/api/v1/me/following/users/activity').flush(list);
      http
        .match((req) => req.url === '/api/v1/users/u1/following')
        .forEach((req) => req.flush(follows.map((id) => ({ user: { id, displayName: id, avatar: null }, followedAtUtc: '2026-12-25T10:00:00Z' }))));
      http.match('/api/v1/albums/a1').forEach((req) => req.flush(albumDto('a1', 'BAKPAKK')));
      flushAnyLibrary(http);
      await new Promise((resolve) => setTimeout(resolve));
      fixture.detectChanges();
    };
    await flush(activities);
    const el = fixture.nativeElement as HTMLElement;
    const text = (selector: string) => [...el.querySelectorAll(selector)].map((item) => item.textContent?.trim().replace(/\s+/g, ' '));
    return { fixture, http, el, text, flush };
  }

  it('shows who is listening and what the others played last', async () => {
    const { el, text } = await setup([
      activity('Bea', true, '2026-12-25T11:59:00Z'),
      activity('Carl', false, '2026-12-25T09:00:00Z'),
    ]);
    expect(text('.friend-activity__name')).toEqual(['Bea', 'Carl']);
    expect(text('.friend-activity__track')[0]).toBe('Song t-Bea • DESH');
    expect(text('.friend-activity__album')).toEqual(['BAKPAKK', 'BAKPAKK']);
    expect(el.querySelectorAll('.friend-activity__playing').length).toBe(1);
    expect(text('.friend-activity__time')).toEqual(['3 hr']);
    expect(el.querySelector('.friend-activity__sharing')).toBeTruthy();

    const play = vi.spyOn(TestBed.inject(PlayerService), 'play').mockImplementation(() => undefined);
    el.querySelector<HTMLButtonElement>('.friend-activity__play-btn')!.click();
    expect(play).toHaveBeenCalledWith({ kind: 'album', id: 'a1', trackId: 't-Bea' });
  });

  it('looks again every half a minute, and keeps the list meanwhile', async () => {
    const { fixture, http, text, flush } = await setup([activity('Carl', false, '2026-12-25T09:00:00Z')], { sharing: true });
    vi.advanceTimersByTime(30_000);
    TestBed.tick();
    expect(text('.friend-activity__name')).toEqual(['Carl']);
    await flush([activity('Carl', true, '2026-12-25T12:00:10Z')]);
    expect(text('.friend-activity__time')).toEqual([]);
    expect(text('.friend-activity__sharing')).toEqual([]);

    fixture.destroy();
    vi.advanceTimersByTime(60_000);
    http.expectNone('/api/v1/me/following/users/activity');
  });

  it('explains an empty list', async () => {
    expect((await setup([])).text('.friend-activity__empty-title')).toEqual(["It's quiet here"]);
    TestBed.resetTestingModule();
    expect((await setup([], { follows: [] })).text('.friend-activity__empty-title')).toEqual(['See what your friends are playing']);
  });
});
