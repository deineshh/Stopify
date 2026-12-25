import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';
import { CdkContextMenuTrigger } from '@angular/cdk/menu';
import { RouterLink } from '@angular/router';
import { MediaShelf as MediaShelfModel } from '@data/models/catalog.models';
import { MediaCard } from '../media-card/media-card';
import { CollectionMenu } from '../menus/collection-menu';
import { FilterChip } from '../filter-chip/filter-chip';
import { SingleRowDirective } from '../../directives/single-row.directive';

/**
 * A titled row of media cards (mockup `.track-group`). On desktop it shows a single
 * row and hides overflow; on phones the row scrolls horizontally. "Show all" opens it up.
 * A right-click on a card (a long press on phones) opens its menu.
 */
@Component({
  selector: 'app-media-shelf',
  imports: [RouterLink, CdkContextMenuTrigger, MediaCard, CollectionMenu, FilterChip, SingleRowDirective],
  templateUrl: './media-shelf.html',
  styleUrl: './media-shelf.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'track-group',
    '[attr.aria-labelledby]': 'labelledBy()',
    role: 'region',
  },
})
export class MediaShelf {
  readonly shelf = input.required<MediaShelfModel>();
  /** Every row from the start, on a page that's only about these cards. */
  readonly showAll = input(false);

  protected readonly titleId = computed(() => `shelf-${this.shelf().id}-title`);
  protected readonly eyebrowId = computed(() => `shelf-${this.shelf().id}-eyebrow`);
  /** Eyebrow + title, so shelves that share a title ("Aqua Studios") stay distinguishable. */
  protected readonly labelledBy = computed(() =>
    this.shelf().eyebrow ? `${this.eyebrowId()} ${this.titleId()}` : this.titleId(),
  );

  /** Selected filter; resets to the first one whenever the shelf changes. */
  protected readonly activeFilter = linkedSignal(() => this.shelf().filters?.[0] ?? null);
  protected readonly items = computed(() => {
    const kinds = this.activeFilter()?.kinds;
    return kinds ? this.shelf().items.filter((item) => kinds.includes(item.kind)) : this.shelf().items;
  });

  /** Every card is shown, not just one row. */
  protected readonly expanded = linkedSignal({ source: this.shelf, computation: () => this.showAll() });
}
