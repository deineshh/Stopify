import { computed, inject, linkedSignal, signal } from '@angular/core';
import { Router } from '@angular/router';
import { EMPTY, Observable, Subject, catchError, concatMap, finalize, tap } from 'rxjs';
import { toApiError } from '@core/api/api-error';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { Connection } from '@core/connection/connection';
import { ToastService } from '@core/notifications/toast.service';
import { LibraryItem } from '../models/library.models';
import { DownloadStore } from './downloads/download-store';

/**
 * One kind of thing the signed-in user keeps in Your Library next to their playlists (see
 * `SavedAlbums` and `FollowedArtists`). The list loads when a session starts and is dropped on
 * sign-out. A click shows at once and is undone if the API refuses it.
 */
export abstract class LibraryEntries {
  private readonly auth = inject(AuthStore);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly connection = inject(Connection);
  private readonly downloads = inject(DownloadStore);

  /** Changes are sent one at a time, so adding and removing the same thing arrive in that order. */
  private readonly changes = new Subject<Change>();
  /** Changes not answered yet. */
  private readonly pending = signal(0);

  /** Bumped by `reload()` (see `LibraryService` for why it's part of the request). */
  private readonly version = signal(0);

  private readonly entries = apiResource({
    params: () => {
      const userId = this.auth.user()?.id;
      // Not while a change is on its way: the list might not have it yet. It loads again after it.
      return userId && this.pending() === 0 ? { userId, version: this.version() } : undefined;
    },
    stream: () => this.load(),
  });

  /** The last loaded list, kept on screen while a newer one loads; empty once signed out. */
  private readonly loaded = linkedSignal<readonly LibraryItem[] | undefined, readonly LibraryItem[]>({
    source: () => {
      if (this.entries.hasValue()) {
        return this.entries.value();
      }
      return this.auth.user() ? undefined : [];
    },
    computation: (entries, previous) => entries ?? previous?.value ?? [],
  });

  /** Ids in the library, with the clicks not answered yet. */
  private readonly ids = linkedSignal<ReadonlySet<string>>(() => new Set(this.loaded().map((item) => item.id)));

  /** The last one added first. Something just added shows up once the list has loaded again. */
  readonly items = computed(() => this.loaded().filter((item) => this.ids().has(item.id)));
  readonly isLoading = computed(() => this.entries.isLoading());
  readonly error = computed(() => this.entries.error());

  /** The user has removed this one from their library. */
  readonly removed = new Subject<string>();

  constructor() {
    this.changes.pipe(concatMap((change) => this.send(change))).subscribe();
  }

  /** Without a connection only the downloads may be known: they're in the library, too. */
  has(id: string): boolean {
    return (
      this.ids().has(id) ||
      (!this.connection.online() && this.downloads.collections().some((collection) => collection.id === id))
    );
  }

  /** Adds it to Your Library, or removes it. Guests are sent to log in. */
  toggle({ id }: { id: string }): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { redirect: this.router.url } });
      return;
    }
    const added = !this.has(id);
    this.setLocally(id, added);
    this.pending.update((pending) => pending + 1);
    this.changes.next({ id, added });
  }

  reload(): void {
    this.version.update((version) => version + 1);
  }

  protected abstract load(): Observable<LibraryItem[]>;
  protected abstract add(id: string): Observable<void>;
  protected abstract remove(id: string): Observable<void>;

  private send({ id, added }: Change): Observable<void> {
    return (added ? this.add(id) : this.remove(id)).pipe(
      tap(() => {
        this.toast.show(added ? 'Added to Your Library.' : 'Removed from Your Library.');
        if (!added) {
          this.removed.next(id);
        }
      }),
      catchError((error: unknown) => {
        this.setLocally(id, !added);
        this.toast.show(
          toApiError(error).isNetworkError
            ? "Couldn't reach Stopify. Check your connection."
            : "Couldn't update Your Library. Try again.",
        );
        return EMPTY;
      }),
      finalize(() => this.pending.update((pending) => pending - 1)),
    );
  }

  private setLocally(id: string, added: boolean): void {
    this.ids.update((ids) => {
      const next = new Set(ids);
      if (added) {
        next.add(id);
      } else {
        next.delete(id);
      }
      return next;
    });
  }
}

interface Change {
  id: string;
  /** Added to the library, or removed from it. */
  added: boolean;
}
