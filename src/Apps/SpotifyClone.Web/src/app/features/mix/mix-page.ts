import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { CollectionRef } from '@data/models/collection.models';
import { MixView, mixArtists, mixLabel, mixName } from '@data/models/mix.models';
import { MixesService } from '@data/services/mixes.service';
import { DurationPipe } from '@shared/pipes/duration.pipe';
import { CollectionLayout, CollectionMetaItem } from '@shared/ui/collection-layout/collection-layout';
import { CollectionMenu } from '@shared/ui/menus/collection-menu';
import { PageState } from '@shared/ui/page-state/page-state';
import { TrackTable } from '@shared/ui/track-table/track-table';

/** One of the mixes made for the user. Its songs change every day, its address doesn't. */
@Component({
  selector: 'app-mix-page',
  imports: [CollectionLayout, CollectionMenu, PageState, TrackTable],
  templateUrl: './mix-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'mix-page' },
})
export class MixPage {
  readonly id = input.required<string>();

  private readonly mixes = inject(MixesService);
  private readonly appearance = inject(AppearanceStore);
  private readonly auth = inject(AuthStore);

  protected readonly mix = apiResource({
    params: () => this.id(),
    stream: ({ params }) => this.mixes.getMix(params),
  });

  protected readonly eyebrow = computed(() => {
    const name = this.auth.user()?.displayName;
    return name ? `Made for ${name}` : 'Made for you';
  });

  protected readonly meta = computed<CollectionMetaItem[]>(() => {
    const mix = this.mix.hasValue() ? this.mix.value() : undefined;
    if (!mix) {
      return [];
    }
    const count = mix.tracks.length;
    return [{ text: `${count} ${count === 1 ? 'song' : 'songs'}, ${new DurationPipe().transform(mix.totalDurationSeconds, 'long')}` }];
  });

  /** What the "…" menu is about: its songs can be kept in a playlist, tomorrow it has others. */
  protected readonly ref = computed<CollectionRef | null>(() => {
    const mix = this.mix.hasValue() ? this.mix.value() : undefined;
    return mix ? { kind: 'mix', id: mix.id, name: this.name(mix) } : null;
  });

  protected name(mix: MixView): string {
    return mixName(mix, this.appearance.skin());
  }

  protected label(mix: MixView) {
    return mixLabel(mix, this.appearance.skin());
  }

  protected description(mix: MixView): string {
    switch (mix.type) {
      case 'daily':
        return `${mixArtists(mix)}. New songs every day.`;
      case 'onRepeat':
        return "Songs you can't get enough of lately.";
      case 'discover':
        return "Songs you haven't heard here yet, picked from what you listen to. New ones every day.";
    }
  }
}
