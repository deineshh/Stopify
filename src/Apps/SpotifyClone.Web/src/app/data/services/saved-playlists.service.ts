import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { fetchAllPages } from '@core/api/pagination';
import { PlaylistSummaryDto } from '../api/catalog.dtos';
import { LibraryApi } from '../api/library-api';
import { LibraryItem } from '../models/library.models';
import { LibraryEntries } from './library-entries';

/** Other people's playlists the signed-in user saved ("Save to Your Library" on a playlist page). */
@Injectable({ providedIn: 'root' })
export class SavedPlaylists extends LibraryEntries {
  private readonly api = inject(LibraryApi);

  protected override load(): Observable<LibraryItem[]> {
    return fetchAllPages((page) => this.api.savedPlaylists(page)).pipe(
      map((saved) => saved.map(({ playlist }) => toLibraryItem(playlist))),
    );
  }

  protected override add(id: string): Observable<void> {
    return this.api.savePlaylist(id);
  }

  protected override remove(id: string): Observable<void> {
    return this.api.removePlaylist(id);
  }
}

function toLibraryItem(playlist: PlaylistSummaryDto): LibraryItem {
  return {
    id: playlist.id,
    title: playlist.name,
    kind: 'playlist',
    cover: imageUrl(playlist.customCover?.imageId ?? playlist.generatedCoverImageIds[0], '') || undefined,
    link: ['/playlist', playlist.id],
    saved: true,
  };
}
