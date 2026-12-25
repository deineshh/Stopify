import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { switchMap } from 'rxjs';
import { apiResource } from '@core/connection/api-resource';
import { CatalogApi } from '@data/api/catalog-api';
import { Track } from '@data/models/catalog.models';
import { PlaybackTarget } from '@data/models/player.models';
import { PlayerService } from '@data/services/player.service';
import { TrackLookup } from '@data/services/track-lookup.service';
import { TrackMenu } from '@shared/ui/menus/track-menu';
import { PageState } from '@shared/ui/page-state/page-state';
import { SidebarTrackRow } from '@shared/ui/sidebar-track-row/sidebar-track-row';

const RELATED_SONGS = 20;

/** YouTune's "Related" tab: songs like the one that's playing. Playing one starts its radio. */
@Component({
  selector: 'app-youtune-related',
  imports: [PageState, SidebarTrackRow, TrackMenu],
  template: `
    @if (songs.hasValue()) {
      <h2 class="yt-related__title">You might also like</h2>
      <div role="list">
        @for (song of songs.value(); track song.id) {
          <app-sidebar-track-row role="listitem" [track]="song" [target]="radio(song)" [menu]="menu" />
        } @empty {
          <p class="yt-related__empty">Nothing like this song yet.</p>
        }
      </div>
    } @else {
      <app-page-state thing="song" [loading]="songs.isLoading()" [error]="songs.error()" (retry)="songs.reload()" />
    }
    <app-track-menu #menu />
  `,
  styles: `
    :host {
      display: block;
      min-height: 0;
      overflow-y: auto;
    }

    .yt-related__title {
      font-size: 1.125rem;
      font-weight: bold;
      padding: 16px 8px 8px;
    }

    .yt-related__empty {
      color: var(--color-text-muted);
      font-size: 0.875rem;
      padding: 8px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class YoutuneRelated {
  private readonly catalog = inject(CatalogApi);
  private readonly lookup = inject(TrackLookup);
  private readonly player = inject(PlayerService);

  protected readonly songs = apiResource({
    params: () => this.player.track()?.id,
    stream: ({ params: id }) =>
      this.catalog.relatedTracks(id, RELATED_SONGS).pipe(switchMap((songs) => this.lookup.tracks(songs))),
  });

  protected radio(song: Track): PlaybackTarget {
    return { kind: 'radio', id: song.id, trackId: song.id };
  }
}
