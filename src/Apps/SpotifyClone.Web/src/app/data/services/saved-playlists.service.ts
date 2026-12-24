import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { fetchAllPages } from '@core/api/pagination';
import { LibraryApi } from '../api/library-api';
import { SavedPlaylistDto } from '../api/library.dtos';
import { LibraryItem } from '../models/library.models';
import { LibraryEntries } from './library-entries';

/** Other people's playlists the signed-in user saved ("Save to Your Library" on a playlist page). */
@Injectable({ providedIn: 'root' })
export class SavedPlaylists extends LibraryEntries {
  private readonly api = inject(LibraryApi);

  protected override load(): Observable<LibraryItem[]> {
    return fetchAllPages((page) => this.api.savedPlaylists(page)).pipe(
      map((saved) => saved.map(toLibraryItem)),
    );
  }

  protected override add(id: string): Observable<void> {
    return this.api.savePlaylist(id);
  }

  protected override remove(id: string): Observable<void> {
    return this.api.removePlaylist(id);
  }
}

function toLibraryItem({ playlist, savedAtUtc }: SavedPlaylistDto): LibraryItem {
  return {
    id: playlist.id,
    title: playlist.name,
    kind: 'playlist',
    cover: imageUrl(playlist.customCover?.imageId ?? playlist.generatedCoverImageIds[0], '') || undefined,
    addedAt: Date.parse(savedAtUtc),
    link: ['/playlist', playlist.id],
    saved: true,
  };
}
