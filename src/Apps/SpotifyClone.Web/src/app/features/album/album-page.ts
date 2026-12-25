import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { apiResource } from '@core/connection/api-resource';
import { CollectionRef } from '@data/models/collection.models';
import { CollectionService } from '@data/services/collection.service';
import { SavedAlbums } from '@data/services/saved-albums.service';
import { CollectionLayout, CollectionMetaItem } from '@shared/ui/collection-layout/collection-layout';
import { CollectionMenu } from '@shared/ui/menus/collection-menu';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { PageState } from '@shared/ui/page-state/page-state';
import { TrackTable } from '@shared/ui/track-table/track-table';
import { DurationPipe } from '@shared/pipes/duration.pipe';

@Component({
  selector: 'app-album-page',
  imports: [DatePipe, CollectionLayout, CollectionMenu, MediaShelf, PageState, TrackTable],
  templateUrl: './album-page.html',
  styleUrl: './album-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'album-page' },
})
export class AlbumPage {
  readonly id = input.required<string>();

  private readonly collections = inject(CollectionService);
  protected readonly savedAlbums = inject(SavedAlbums);

  protected readonly album = apiResource({
    params: () => this.id(),
    stream: ({ params }) => this.collections.getAlbum(params),
  });

  /** What the "…" menu is about. */
  protected readonly ref = computed<CollectionRef | null>(() => {
    const album = this.album.hasValue() ? this.album.value() : undefined;
    return album ? { kind: 'album', id: album.id, name: album.title, artists: album.artists } : null;
  });

  private readonly datePipe = new DatePipe('en-US');

  protected readonly meta = computed<CollectionMetaItem[]>(() => {
    const album = this.album.hasValue() ? this.album.value() : undefined;
    if (!album) {
      return [];
    }
    const items: CollectionMetaItem[] = album.artists.map((artist) => ({ text: artist.name, link: ['/artist', artist.id] }));
    if (album.releaseDate) {
      items.push({
        text: this.datePipe.transform(album.releaseDate, 'y', 'UTC') ?? '',
        title: this.datePipe.transform(album.releaseDate, 'MMMM d, y', 'UTC') ?? '',
      });
    }
    const count = album.tracks.length;
    items.push({ text: `${count} ${count === 1 ? 'song' : 'songs'}, ${new DurationPipe().transform(album.totalDurationSeconds, 'long')}` });
    return items;
  });
}
