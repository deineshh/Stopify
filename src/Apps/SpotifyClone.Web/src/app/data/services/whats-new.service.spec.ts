import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { FollowedArtists } from './followed-artists.service';
import { WhatsNew } from './whats-new.service';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { TEST_USER } from '../../testing/auth.fixtures';
import { albumSummaryDto } from '../../testing/catalog.fixtures';
import { provideTestDefaults } from '../../testing/test-providers';

describe('WhatsNew', () => {
  beforeEach(() => localStorage.clear());

  function setup(status: 'authenticated' | 'anonymous' = 'authenticated') {
    const auth = mockAuthStore(status);
    TestBed.configureTestingModule({ providers: [...provideTestDefaults(), auth.provider] });
    const http = TestBed.inject(HttpTestingController);
    const whatsNew = TestBed.inject(WhatsNew);
    const flush = async (...ids: string[]) => {
      TestBed.tick();
      http
        .expectOne((req) => req.url === '/api/v1/me/following/artists/releases')
        .flush(ids.map((id) => ({ ...albumSummaryDto(id), releaseDateUtc: '2026-12-20T00:00:00Z' })));
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
    };
    return { http, whatsNew, auth: auth.mock, flush };
  }

  const ids = (cards: readonly { id: string }[]) => cards.map((card) => card.id);

  it('knows what the user has not seen yet, also after a reload of the page', async () => {
    const { whatsNew, flush } = setup();
    expect(whatsNew.loaded()).toBe(false);
    await flush('a2', 'a1');
    expect(whatsNew.releases()[0]).toMatchObject({ id: 'a2', title: 'Album a2', meta: ['Dec 20'] });
    expect(ids(whatsNew.unseen())).toEqual(['a2', 'a1']);

    whatsNew.markSeen();
    expect(whatsNew.unseen()).toEqual([]);
    expect(ids(whatsNew.releases())).toEqual(['a2', 'a1']);

    TestBed.resetTestingModule();
    const again = setup();
    await again.flush('a3', 'a2', 'a1');
    expect(ids(again.whatsNew.unseen())).toEqual(['a3']);
  });

  it('looks again after the user follows an artist, and remembers what was seen per user', async () => {
    const { whatsNew, auth, flush } = setup();
    await flush('a1');
    whatsNew.markSeen();
    TestBed.inject(FollowedArtists).changed.next('desh');
    await flush('a2', 'a1');
    expect(ids(whatsNew.unseen())).toEqual(['a2']);

    auth.signIn({ ...TEST_USER, id: 'u2' });
    await flush('a1');
    expect(ids(whatsNew.unseen())).toEqual(['a1']);
  });

  it('copes with a broken storage, and asks nothing for guests', async () => {
    localStorage.setItem('stopify.whats-new.u1', '{oops');
    const { whatsNew, flush } = setup();
    await flush('a1');
    expect(ids(whatsNew.unseen())).toEqual(['a1']);

    TestBed.resetTestingModule();
    const guest = setup('anonymous');
    TestBed.tick();
    guest.http.expectNone((req) => req.url.endsWith('/releases'));
    expect(guest.whatsNew.releases()).toEqual([]);
  });
});
