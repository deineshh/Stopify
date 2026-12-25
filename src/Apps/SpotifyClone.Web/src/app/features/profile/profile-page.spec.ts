import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ProfilePage } from './profile-page';
import { ToastService } from '@core/notifications/toast.service';
import { ProfileDialogs } from '@shared/ui/dialogs/profile-dialogs';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { artistDto, trackDto } from '../../testing/catalog.fixtures';
import { flushAnyLibrary } from '../../testing/library.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('ProfilePage', () => {
  const playlist = {
    id: 'p1',
    name: 'Road trip',
    ownerId: 'u2',
    ownerName: 'Anna',
    isPublic: true,
    type: 'UserCreated',
    customCoverImageId: null,
    generatedCoverImageIds: [],
    collaborators: [],
  };

  /** Names of followers and of who is followed: `{ 'u2/followers': ['Bea'] }`. */
  type People = Record<string, string[]>;

  async function setup(id: string, { found = true, playlists = [playlist] as object[], people = {} as People } = {}) {
    const auth = mockAuthStore('authenticated');
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ProfilePage);
    fixture.componentRef.setInput('id', id);
    fixture.detectChanges();
    /** Followers and following, of the profile and for the Follow button. */
    const flushPeople = () => {
      for (const request of http.match((req) => /\/(followers|following)$/.test(req.url)).filter((req) => !req.cancelled)) {
        const names = people[request.request.url.split('/').slice(-2).join('/')] ?? [];
        const users = names.map((name) => ({ id: name.toLowerCase(), displayName: name, avatar: null }));
        request.flush(users.map((user) => ({ user, followedAtUtc: '2026-12-25T10:00:00Z' })));
      }
    };

    const settle = async () => {
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
      flushAnyLibrary(http);
      flushPeople();
      await fixture.whenStable();
      fixture.detectChanges();
    };

    http
      .expectOne(`/api/v1/users/${id}`)
      .flush(
        found ? { id, displayName: id === 'u1' ? TEST_USER.displayName : 'Anna', role: 'listener', avatar: null } : null,
        found ? undefined : { status: 404, statusText: 'Not Found' },
      );
    // Nobody waits for the playlists of someone who doesn't exist.
    for (const request of http.match((req) => req.params.has('ownerId')).filter((req) => !req.cancelled)) {
      request.flush(playlists);
    }
    flushPeople();
    for (const request of http.match((req) => req.url === '/api/v1/me/top/artists')) {
      request.flush([artistDto('desh')]);
    }
    for (const request of http.match((req) => req.url === '/api/v1/me/top/tracks')) {
      request.flush([trackDto('t1', 'a1', { albumId: null })]);
    }
    await settle();
    const el = fixture.nativeElement as HTMLElement;
    const text = (selector: string) => [...el.querySelectorAll(selector)].map((item) => item.textContent?.trim());
    return { fixture, http, el, auth: auth.mock, text, settle, flushPeople };
  }

  const menu = () => [...document.querySelectorAll('.cdk-overlay-container .menu .menu__label')].map((l) => l.textContent?.trim());
  const more = (el: HTMLElement) => el.querySelector<HTMLButtonElement>('.playlist-page__main-section--more-options-btn')!;

  afterEach(() => {
    document.querySelectorAll('.cdk-overlay-container').forEach((container) => (container.innerHTML = ''));
  });

  it("shows someone's public playlists, and nothing to play or edit", async () => {
    const { el, text, settle } = await setup('u2');
    expect(text('h1')).toEqual(['Anna']);
    expect(text('.playlist-page__info-section--header-text')).toEqual(['Profile']);
    expect(text('.playlist-page__info-section--meta-text')).toEqual(['1 public playlist']);
    expect(text('.track-group__header-group--title-text')).toEqual(['Public playlists']);
    expect(el.querySelector('.playlist-page__info-section--cover')?.getAttribute('src')).toBe('/assets/images/person.svg');
    expect(el.querySelector('.playlist-page__main-section--play-btn')).toBeNull();
    expect(el.querySelector('.playlist-page__info-section--title-btn')).toBeNull();

    more(el).click();
    await settle();
    expect(menu()).toEqual(['Copy link']);
  });

  it('shows the user what they play the most and lets them edit', async () => {
    const { fixture, el, text, auth, settle } = await setup('u1', { playlists: [] });
    const edit = vi.spyOn(TestBed.inject(ProfileDialogs), 'edit').mockResolvedValue();
    expect(text('.track-group__header-group--title-text')).toEqual(['Top artists this month']);
    expect(el.querySelector('.playlist-page__main-section--follow-btn')).toBeNull();
    expect(text('.profile-page__title')).toEqual(['Top songs this month']);
    expect(el.querySelectorAll('.track-table__track').length).toBe(1);
    expect(text('.profile-page__empty')).toEqual(['Playlists you make public will appear here.']);

    el.querySelector<HTMLButtonElement>('.playlist-page__info-section--title-btn')!.click();
    expect(edit).toHaveBeenCalledTimes(1);
    more(el).click();
    await settle();
    expect(menu()).toEqual(['Edit profile', 'Copy link']);

    // A new name or photo shows without loading the page again.
    auth.signIn({ ...TEST_USER, displayName: 'Aqua', avatar: { imageId: 'me', width: 300, height: 300 } });
    fixture.detectChanges();
    expect(text('h1')).toEqual(['Aqua']);
    expect(el.querySelector('.playlist-page__info-section--cover')?.getAttribute('src')).toBe('/images/me/image.webp');
  });

  it("shows who follows them and lets the user follow them", async () => {
    const people: People = { 'u2/followers': ['Bea', 'Carl'], 'u2/following': ['Dora'] };
    const { http, el, text, settle, flushPeople } = await setup('u2', { people });
    expect(text('.playlist-page__info-section--meta-text')).toEqual(['1 public playlist', '2 followers', '1 following']);
    expect(text('.track-group__header-group--title-text')).toEqual(['Public playlists', 'Followers', 'Following']);
    const follow = () => el.querySelector<HTMLButtonElement>('.playlist-page__main-section--follow-btn')!;
    expect(follow().textContent?.trim()).toBe('Follow');

    follow().click();
    await settle();
    expect(follow().textContent?.trim()).toBe('Following');
    people['u2/followers'].push('Aqua');
    people['u1/following'] = ['u2'];
    http.expectOne('/api/v1/me/following/users/u2').flush(null);
    TestBed.tick();
    http.expectOne('/api/v1/users/u2').flush({ id: 'u2', displayName: 'Anna', role: 'listener', avatar: null });
    http.match((req) => req.params.has('ownerId')).forEach((req) => req.flush([]));
    flushPeople();
    await settle();
    expect(text('.playlist-page__info-section--meta-text')).toContain('3 followers');
  });

  it("lets admins change someone's role", async () => {
    const { el, auth, http, settle } = await setup('u2');
    auth.signIn({ ...TEST_USER, role: 'admin' });
    const toast = vi.spyOn(TestBed.inject(ToastService), 'show');
    const item = (label: string) =>
      [...document.querySelectorAll<HTMLButtonElement>('.cdk-overlay-container .menu__item')].find((i) => i.textContent?.trim() === label)!;
    const choose = async (label: string) => {
      more(el).click();
      await settle();
      item('Role').click();
      await settle();
      const checked = document.querySelector('[role="menuitemradio"][aria-checked="true"]')?.textContent?.trim();
      item(label).click();
      await settle();
      return checked;
    };

    expect(await choose('Creator')).toBe('Listener');
    const req = http.expectOne('/api/v1/admin/users/u2/role');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ role: 'creator' });
    req.flush(null);
    expect(toast).toHaveBeenLastCalledWith('Anna is a creator now.');

    // The same one again changes nothing.
    expect(await choose('Creator')).toBe('Creator');
    http.expectNone('/api/v1/admin/users/u2/role');

    await choose('Admin');
    http.expectOne('/api/v1/admin/users/u2/role').flush(null, { status: 500, statusText: 'Error' });
    expect(toast).toHaveBeenLastCalledWith("Couldn't change the role of Anna. Try again.");
  });

  it('says so when there is no such user', async () => {
    const { el } = await setup('u3', { found: false });
    expect(el.textContent).toContain("Couldn't find that profile");
  });
});
