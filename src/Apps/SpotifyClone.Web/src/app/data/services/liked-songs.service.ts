import { Injectable, Injector, computed, inject, linkedSignal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map } from 'rxjs';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { ToastService } from '@core/notifications/toast.service';
import { CatalogApi } from '../api/catalog-api';
import { PlaylistRef } from '../models/playlist.models';
import { DownloadStore } from './downloads/download-store';
import { PlaylistEditor } from './playlist-editor.service';

const LIKED_SONGS_NAME = 'Liked Songs';

/**
 * The signed-in user's Liked Songs: the `LikedTracks` system playlist the API creates for every
 * account. Saving a song adds it to that playlist (through `PlaylistEditor`, so the library and an
 * open Liked Songs page update too). A click shows at once and is undone if the API refuses it.
 */
@Injectable({ providedIn: 'root' })
export class LikedSongs {
  private readonly api = inject(CatalogApi);
  private readonly auth = inject(AuthStore);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly downloads = inject(DownloadStore);

  /** What's known of it without a connection, if it's downloaded. */
  private readonly downloaded = computed(() =>
    this.downloads.collections().find((collection) => collection.kind === 'playlist' && collection.likedSongs),
  );

  private readonly playlistResource = apiResource({
    params: () => this.auth.user()?.id,
    stream: () =>
      this.api.myPlaylists({ pageSize: 1 }, { type: 'LikedTracks' }).pipe(map((page) => page.items[0] ?? null)),
  });

  /** The Liked Songs playlist's id, once known (null for guests or before it loads). */
  readonly playlistId = computed(() =>
    this.playlistResource.hasValue()
      ? (this.playlistResource.value()?.id ?? null)
      : this.auth.user()
        ? (this.downloaded()?.id ?? null)
        : null,
  );

  private readonly songsResource = apiResource({
    params: () => {
      const id = this.playlistId();
      // The revision changes whenever a song is added or removed anywhere in the app.
      return id ? { id, revision: this.editor.revision(id) } : undefined;
    },
    stream: ({ params }) =>
      this.api.playlist(params.id).pipe(map((playlist) => new Set(playlist.tracks.map((track) => track.id)))),
  });

  /** Song ids in Liked Songs. Keeps the last list while a newer one loads; empty when signed out. */
  private readonly liked = linkedSignal<ReadonlySet<string> | undefined, ReadonlySet<string>>({
    source: () => (this.songsResource.hasValue() ? this.songsResource.value() : undefined),
    computation: (songs, previous) =>
      songs ?? (this.auth.user() ? (previous?.value ?? new Set(this.downloaded()?.view.tracks.map((track) => track.id))) : new Set()),
  });

  isLiked(trackId: string): boolean {
    return this.liked().has(trackId);
  }

  isLikedSongs(playlistId: string | null | undefined): boolean {
    return !!playlistId && playlistId === this.playlistId();
  }

  /** Adds the song to Liked Songs, or removes it. Guests are sent to log in. */
  toggle(track: { id: string }): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { redirect: this.router.url } });
      return;
    }
    const id = this.playlistId();
    if (!id) {
      this.toast.show("Couldn't reach your Liked Songs. Try again in a moment.");
      return;
    }
    const playlist: Pick<PlaylistRef, 'id' | 'name'> = { id, name: LIKED_SONGS_NAME };
    const like = !this.isLiked(track.id);
    this.setLocally(track.id, like);
    const request: Observable<void> = like
      ? this.editor.addTrack(playlist, track.id)
      : this.editor.removeTrack(playlist, track.id);
    let done = false;
    request.subscribe({
      next: () => (done = true),
      // The editor has already said what went wrong: put the button back and check the real list
      // (an "already in Liked Songs" refusal means this page's list was out of date).
      complete: () => {
        if (!done) {
          this.setLocally(track.id, !like);
          this.songsResource.reload();
        }
      },
    });
  }

  private setLocally(trackId: string, liked: boolean): void {
    this.liked.update((songs) => {
      const next = new Set(songs);
      if (liked) {
        next.add(trackId);
      } else {
        next.delete(trackId);
      }
      return next;
    });
  }

  /**
   * Looked up on use: the editor depends on the library, which shows Liked Songs, so injecting
   * it while these services are being created would be circular.
   */
  private get editor(): PlaylistEditor {
    return this.injector.get(PlaylistEditor);
  }
}
