import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, of } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { apiResource } from '@core/connection/api-resource';
import { LayoutStore } from '@core/layout/layout.store';
import { CatalogApi } from '../api/catalog-api';

import { EntityRef } from '../models/catalog.models';
import { Mix, mixName } from '../models/mix.models';
import { PlaybackContextRef } from '../models/player.models';
import { DownloadStore } from './downloads/download-store';
import { MixesService } from './mixes.service';
import { PlaybackSession } from './playback/playback-session';
import { PlayerService } from './player.service';
import { TrackLookup } from './track-lookup.service';

export interface PlayingContext {
  name: string;
  /** Null for a search from before the page was loaded: what was searched for isn't known any more. */
  link: readonly string[] | null;
}

export interface ArtistSpotlight {
  artist: EntityRef;
  avatar: string;
  bio: string | null;
  verified: boolean;
}

/**
 * What the right-hand panels show about the current song: what it plays from (an album, a
 * playlist, an artist, a genre, a mood, a radio, a mix or a search), its first artist and the queue.
 * Each part loads on its own; the queue only while a panel is on screen.
 */
@Injectable({ providedIn: 'root' })
export class NowPlayingService {
  private readonly player = inject(PlayerService);
  private readonly catalog = inject(CatalogApi);
  private readonly session = inject(PlaybackSession);
  private readonly downloads = inject(DownloadStore);
  private readonly lookup = inject(TrackLookup);
  private readonly mixes = inject(MixesService);
  private readonly layout = inject(LayoutStore);
  private readonly appearance = inject(AppearanceStore);

  private readonly contextResource = apiResource({
    params: () => this.player.context() ?? undefined,
    stream: ({ params }) => this.loadContext(params),
  });
  readonly context = computed<PlayingContext | null>(() => {
    const context = this.contextResource.hasValue() ? this.contextResource.value() : null;
    return context && 'mix' in context
      ? { name: mixName(context.mix, this.appearance.skin()), link: ['/mix', context.mix.id] }
      : context;
  });

  private readonly artistResource = apiResource({
    params: () => this.player.track()?.artists[0]?.id,
    stream: ({ params: id }) =>
      this.catalog.artist(id).pipe(
        map(
          (artist): ArtistSpotlight => ({
            artist: { id: artist.id, name: artist.name },
            avatar: imageUrl(artist.avatar?.imageId),
            bio: artist.bio?.trim() || null,
            verified: artist.status.toLowerCase() === 'verified',
          }),
        ),
      ),
  });
  readonly artist = computed(() => (this.artistResource.hasValue() ? this.artistResource.value() : null));

  /** Views other than the right panel that show the queue right now (see `openQueueView`). */
  private readonly queueViews = signal(0);

  /** Upcoming songs. Reloaded when the song, shuffle or repeat changes, or a song is queued. */
  private readonly queueResource = apiResource({
    params: () => {
      const track = this.player.track();
      return track && (this.layout.isRightPanelVisible() || this.queueViews() > 0)
        ? {
            trackId: track.id,
            shuffle: this.player.shuffle(),
            repeat: this.player.repeat(),
            queued: this.player.queueRevision(),
            local: this.session.isLocal(),
          }
        : undefined;
    },
    stream: () => this.session.upNext(),
  });
  readonly queue = computed(() => (this.queueResource.hasValue() ? this.queueResource.value() : []));
  readonly queueLoading = computed(() => this.queueResource.isLoading());
  readonly next = computed(() => this.queue()[0] ?? null);

  /**
   * Keeps the queue loaded while a view other than Stopify's right panel shows it (a skin's
   * player page). Call the returned function when that view closes.
   */
  openQueueView(): () => void {
    this.queueViews.update((count) => count + 1);
    let closed = false;
    return () => {
      if (!closed) {
        closed = true;
        this.queueViews.update((count) => count - 1);
      }
    };
  }

  /** A mix is named by the skin, so it's left as it is. */
  private loadContext(context: PlaybackContextRef): Observable<PlayingContext | { mix: Pick<Mix, 'id' | 'type' | 'number'> }> {
    if (context.kind === 'album' || context.kind === 'playlist') {
      const downloaded = this.downloads.find({ kind: context.kind, id: context.id });
      if (downloaded) {
        return of({ name: downloaded.view.title, link: [`/${context.kind}`, context.id] });
      }
    }
    switch (context.kind) {
      case 'album':
        return this.catalog.album(context.id).pipe(map(({ id, title }) => ({ name: title, link: ['/album', id] })));
      case 'playlist':
        return this.catalog.playlist(context.id).pipe(map(({ id, name }) => ({ name, link: ['/playlist', id] })));
      case 'artist':
        return this.catalog.artist(context.id).pipe(map(({ id, name }) => ({ name, link: ['/artist', id] })));
      case 'genre':
      case 'mood':
        return this.catalog
          .genre(context.kind, context.id)
          .pipe(map(({ id, name }) => ({ name, link: [`/${context.kind}`, id] })));
      case 'radio':
        return this.lookup
          .track(context.id)
          .pipe(map(({ title, album }) => ({ name: `${title} Radio`, link: album.id ? ['/album', album.id] : null })));
      case 'mix':
        return this.mixes.getMixInfo(context.id).pipe(map((mix) => ({ mix })));
      case 'search':
        return of(
          context.query
            ? { name: `“${context.query}” in Search`, link: ['/search', context.query] }
            : { name: 'Search', link: null },
        );
    }
  }
}
