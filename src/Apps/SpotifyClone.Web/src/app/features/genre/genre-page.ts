import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal } from '@angular/core';
import { apiResource } from '@core/connection/api-resource';
import { GenreKind } from '@data/models/catalog.models';
import { CatalogService } from '@data/services/catalog.service';
import { CollectionLayout } from '@shared/ui/collection-layout/collection-layout';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { PageState } from '@shared/ui/page-state/page-state';
import { TrackTable } from '@shared/ui/track-table/track-table';

/** How many songs show until "See more". */
const COLLAPSED_TRACKS = 10;

/** A genre or a mood: its most played songs, who makes them and what's new. */
@Component({
  selector: 'app-genre-page',
  imports: [CollectionLayout, MediaShelf, PageState, TrackTable],
  templateUrl: './genre-page.html',
  styleUrl: './genre-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'genre-page' },
})
export class GenrePage {
  /** From the route's data. */
  readonly kind = input.required<GenreKind>();
  readonly id = input.required<string>();

  private readonly catalog = inject(CatalogService);

  protected readonly genre = apiResource({
    params: () => ({ kind: this.kind(), id: this.id() }),
    stream: ({ params }) => this.catalog.getGenre(params.kind, params.id),
  });

  /** All the songs instead of the first few. */
  protected readonly expanded = linkedSignal({ source: this.id, computation: () => false });
  private readonly allTracks = computed(() => (this.genre.hasValue() ? this.genre.value().popularTracks : []));
  protected readonly tracks = computed(() =>
    this.expanded() ? this.allTracks() : this.allTracks().slice(0, COLLAPSED_TRACKS),
  );
  protected readonly expandable = computed(() => this.allTracks().length > COLLAPSED_TRACKS);
}
