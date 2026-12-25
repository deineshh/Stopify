import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { apiResource } from '@core/connection/api-resource';
import { CollectionRef } from '@data/models/collection.models';
import { CollectionService } from '@data/services/collection.service';
import { FollowedArtists } from '@data/services/followed-artists.service';
import { CollectionLayout } from '@shared/ui/collection-layout/collection-layout';
import { CollectionMenu } from '@shared/ui/menus/collection-menu';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { PageState } from '@shared/ui/page-state/page-state';
import { TrackTable } from '@shared/ui/track-table/track-table';

@Component({
  selector: 'app-artist-page',
  imports: [CollectionLayout, CollectionMenu, MediaShelf, PageState, TrackTable],
  templateUrl: './artist-page.html',
  styleUrl: './artist-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'artist-page' },
})
export class ArtistPage {
  readonly id = input.required<string>();

  private readonly collections = inject(CollectionService);
  protected readonly followedArtists = inject(FollowedArtists);

  protected readonly artist = apiResource({
    params: () => this.id(),
    stream: ({ params }) => this.collections.getArtist(params),
  });

  /** What the "…" menu is about. */
  protected readonly ref = computed<CollectionRef | null>(() => {
    const artist = this.artist.hasValue() ? this.artist.value() : undefined;
    return artist ? { kind: 'artist', id: artist.id, name: artist.name } : null;
  });
}
