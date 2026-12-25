import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { formatDate } from '@angular/common';
import { map } from 'rxjs';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { AlbumSummaryDto } from '../api/catalog.dtos';
import { albumToCard } from '../api/catalog.mappers';
import { LibraryApi } from '../api/library-api';
import { MediaCard } from '../models/catalog.models';
import { FollowedArtists } from './followed-artists.service';

const STORAGE_KEY = 'stopify.whats-new';
const MAX_RELEASES = 50;

/**
 * The new music of the artists the user follows (the last 90 days), and what of it they haven't
 * seen yet. What was seen is remembered per user on this device.
 */
@Injectable({ providedIn: 'root' })
export class WhatsNew {
  private readonly auth = inject(AuthStore);
  private readonly api = inject(LibraryApi);

  private readonly resource = apiResource({
    params: () => {
      const userId = this.auth.user()?.id;
      return userId ? { userId } : undefined;
    },
    stream: () =>
      this.api.newReleases({ pageSize: MAX_RELEASES }).pipe(map(({ items }) => items.map(toCard))),
  });

  /** The newest first. */
  readonly releases = computed<readonly MediaCard[]>(() => (this.resource.hasValue() ? this.resource.value() : []));
  readonly loaded = computed(() => this.resource.hasValue());
  readonly isLoading = computed(() => this.resource.isLoading());
  readonly error = computed(() => this.resource.error());

  private readonly seen = linkedSignal<ReadonlySet<string>>(() => new Set(readSeen(this.auth.user()?.id)));
  readonly unseen = computed(() => this.releases().filter((release) => !this.seen().has(release.id)));

  constructor() {
    inject(FollowedArtists).changed.subscribe(() => this.reload());
  }

  reload(): void {
    this.resource.reload();
  }

  markSeen(): void {
    const userId = this.auth.user()?.id;
    if (userId && this.unseen().length) {
      // Only what's still in the list: older ones don't come back.
      const ids = this.releases().map((release) => release.id);
      this.seen.set(new Set(ids));
      storeSeen(userId, ids);
    }
  }
}

function toCard(album: AlbumSummaryDto): MediaCard {
  return {
    ...albumToCard(album),
    meta: album.releaseDateUtc ? [formatDate(album.releaseDateUtc, 'MMM d', 'en-US', 'UTC')] : undefined,
  };
}

function readSeen(userId: string | undefined): string[] {
  try {
    const stored = JSON.parse(globalThis.localStorage?.getItem(`${STORAGE_KEY}.${userId}`) ?? '[]') as unknown;
    return Array.isArray(stored) ? stored.filter((id): id is string => typeof id === 'string') : [];
  } catch {
    return [];
  }
}

function storeSeen(userId: string, ids: readonly string[]): void {
  try {
    globalThis.localStorage?.setItem(`${STORAGE_KEY}.${userId}`, JSON.stringify(ids));
  } catch {
    // Storage is blocked or full: they count as new again after a reload.
  }
}
