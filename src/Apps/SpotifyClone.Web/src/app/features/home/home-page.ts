import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '@core/auth/auth.store';
import { LayoutStore } from '@core/layout/layout.store';
import { MediaCard } from '@data/models/catalog.models';
import { LIKED_SONGS_COVER } from '@data/models/library.models';
import { Mix, mixArtists, mixLabel } from '@data/models/mix.models';
import { CatalogService, HomeShelf } from '@data/services/catalog.service';
import { DownloadStore } from '@data/services/downloads/download-store';
import { downloadToCard } from '@data/services/downloads/downloaded-views';
import { LikedSongs } from '@data/services/liked-songs.service';
import { MixesService } from '@data/services/mixes.service';
import { FilterChip } from '@shared/ui/filter-chip/filter-chip';
import { MediaShelf } from '@shared/ui/media-shelf/media-shelf';
import { PlayButton } from '@shared/ui/play-button/play-button';
import { UserMenu } from '@layout/global-header/user-menu/user-menu';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { apiResource } from '@core/connection/api-resource';
import { Connection } from '@core/connection/connection';
import { ViewportService } from '@core/layout/viewport.service';

type HomeFilter = 'all' | 'music' | 'podcasts';

/** Distance (px) over which the sticky header fades to black (mockup homePageHeaderBgChangeOnScroll.js). */
const HEADER_FADE_DISTANCE = 100;

@Component({
  selector: 'app-home-page',
  imports: [RouterLink, FilterChip, MediaShelf, PlayButton, UserMenu],
  templateUrl: './home-page.html',
  styleUrl: './home-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'home-page' },
})
export class HomePage {
  private readonly layout = inject(LayoutStore);
  private readonly catalog = inject(CatalogService);
  private readonly mixes = inject(MixesService);
  private readonly auth = inject(AuthStore);
  private readonly appearance = inject(AppearanceStore);
  private readonly viewport = inject(ViewportService);
  private readonly likedSongs = inject(LikedSongs);
  private readonly connection = inject(Connection);
  private readonly downloads = inject(DownloadStore);

  /** Phones have no header: the account menu sits here, like in Spotify's app (unless the skin has a top bar). */
  protected readonly showAvatar = computed(
    () => this.viewport.isMobile() && this.auth.isAuthenticated() && !this.appearance.skin().phoneTopBar,
  );

  protected readonly shelves = apiResource({ stream: () => this.catalog.getHomeShelves() });

  /** Re-runs when the session resolves, swapping new albums for what the user played. */
  protected readonly picks = apiResource({
    params: () => this.auth.isAuthenticated(),
    stream: ({ params: signedIn }) => this.catalog.getHomePicks(signedIn),
  });

  /** On its own, so the rest doesn't wait: the first look of the day makes new mixes. */
  private readonly madeForYou = apiResource({
    params: () => this.auth.isAuthenticated() || undefined,
    stream: () => this.mixes.getMadeForYou(),
  });

  protected readonly filters: readonly { id: HomeFilter; label: string }[] = [
    { id: 'all', label: 'All' },
    { id: 'music', label: 'Music' },
    { id: 'podcasts', label: 'Podcasts' },
  ];
  protected readonly activeFilter = signal<HomeFilter>('all');

  private readonly madeForYouShelves = computed<HomeShelf[]>(() => {
    const { mixes, albums } = this.madeForYou.hasValue() ? this.madeForYou.value() : { mixes: [], albums: [] };
    const skinTitle = this.appearance.skin().mixesTitle;
    const userName = this.auth.user()?.displayName;
    return [
      {
        id: 'mixes',
        eyebrow: skinTitle || !userName ? undefined : 'Made for',
        title: skinTitle ?? userName ?? 'Made for you',
        items: mixes.map((mix) => this.mixCard(mix)),
        category: 'music',
      },
      { id: 'recommended', title: 'Albums you might like', items: albums, category: 'music' },
    ];
  });

  private readonly recentlyPlayed = computed<HomeShelf>(() => ({
    id: 'recently-played',
    title: this.appearance.skin().recentlyPlayedTitle ?? 'Recently played',
    items: this.picks.hasValue() ? this.picks.value().recentlyPlayed.map((card) => this.withLikedSongsCover(card)) : [],
    category: 'music',
  }));

  /** There's no connection, and Home hadn't been loaded before. */
  protected readonly isOffline = computed(() => !this.connection.online() && this.shelves.isLoading());

  private readonly downloaded = computed<HomeShelf>(() => ({
    id: 'downloads',
    title: 'Your downloads',
    items:
      this.isOffline() && this.auth.isAuthenticated()
        ? this.downloads.collections().map((collection) => this.withLikedSongsCover(downloadToCard(collection)))
        : [],
    category: 'music',
  }));

  protected readonly visibleShelves = computed(() => {
    const [mixes, recommended] = this.madeForYouShelves();
    const shelves = [
      ...[this.downloaded(), mixes, this.recentlyPlayed(), recommended].filter((shelf) => shelf.items.length > 0),
      ...(this.shelves.hasValue() ? this.shelves.value() : []),
    ];
    const filter = this.activeFilter();
    return filter === 'all' ? shelves : shelves.filter((shelf) => shelf.category === filter);
  });

  protected readonly visibleShortcuts = computed(() =>
    this.activeFilter() !== 'podcasts' && this.picks.hasValue()
      ? this.picks.value().shortcuts.map((shortcut) => this.withLikedSongsCover(shortcut))
      : [],
  );

  protected readonly headerBackground = computed(() => {
    const opacity = Math.min(this.layout.mainScrollTop() / HEADER_FADE_DISTANCE, 1);
    return `rgba(0, 0, 0, ${opacity})`;
  });

  private mixCard(mix: Mix): MediaCard {
    return {
      id: mix.id,
      kind: 'mix',
      cover: mix.cover,
      coverLabel: mixLabel(mix, this.appearance.skin()),
      shape: 'rounded',
      text: [mixArtists(mix)],
    };
  }

  private withLikedSongsCover<T extends { id: string; cover: string }>(item: T): T {
    return this.likedSongs.isLikedSongs(item.id) ? { ...item, cover: LIKED_SONGS_COVER } : item;
  }
}
