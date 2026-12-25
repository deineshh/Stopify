import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { FollowedArtists } from '@data/services/followed-artists.service';
import { WhatsNew } from '@data/services/whats-new.service';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { PageState } from '@shared/ui/page-state/page-state';

/** The bell: new music by the artists the user follows, what they haven't seen yet on top. */
@Component({
  selector: 'app-whats-new-page',
  imports: [MediaShelf, PageState],
  templateUrl: './whats-new-page.html',
  styleUrl: './whats-new-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'whats-new-page' },
})
export class WhatsNewPage {
  protected readonly whatsNew = inject(WhatsNew);
  private readonly followedArtists = inject(FollowedArtists);

  /** They stay under "New" while the page is open, though opening it marks them as seen. */
  private readonly fresh = signal<ReadonlySet<string>>(new Set());

  protected readonly shelves = computed(() =>
    [
      { id: 'new', title: 'New', items: this.whatsNew.releases().filter(({ id }) => this.fresh().has(id)) },
      { id: 'earlier', title: 'Earlier', items: this.whatsNew.releases().filter(({ id }) => !this.fresh().has(id)) },
    ].filter((shelf) => shelf.items.length),
  );

  protected readonly followsNobody = computed(
    () => !this.followedArtists.isLoading() && !this.followedArtists.items().length,
  );

  constructor() {
    if (this.whatsNew.loaded()) {
      this.whatsNew.reload(); // The list may be hours old.
    }
    effect(() => {
      const unseen = this.whatsNew.unseen().map((release) => release.id);
      if (unseen.length) {
        untracked(() => {
          this.fresh.update((ids) => new Set([...ids, ...unseen]));
          this.whatsNew.markSeen();
        });
      }
    });
  }
}
