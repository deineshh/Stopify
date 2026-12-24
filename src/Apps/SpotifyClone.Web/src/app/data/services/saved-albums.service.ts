import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { imageUrl } from '@core/api/media';
import { fetchAllPages } from '@core/api/pagination';
import { albumTypeLabel } from '../api/catalog.mappers';
import { LibraryApi } from '../api/library-api';
import { SavedAlbumDto } from '../api/library.dtos';
import { LibraryItem } from '../models/library.models';
import { LibraryEntries } from './library-entries';

/** The albums the signed-in user saved ("Save to Your Library" on an album page). */
@Injectable({ providedIn: 'root' })
export class SavedAlbums extends LibraryEntries {
  private readonly api = inject(LibraryApi);

  protected override load(): Observable<LibraryItem[]> {
    return fetchAllPages((page) => this.api.savedAlbums(page)).pipe(
      map((saved) => saved.map(toLibraryItem)),
    );
  }

  protected override add(id: string): Observable<void> {
    return this.api.saveAlbum(id);
  }

  protected override remove(id: string): Observable<void> {
    return this.api.removeAlbum(id);
  }
}

function toLibraryItem({ album, savedAtUtc }: SavedAlbumDto): LibraryItem {
  return {
    id: album.id,
    title: album.title,
    kind: 'album',
    albumType: albumTypeLabel(album.type),
    cover: imageUrl(album.cover?.imageId, '') || undefined,
    addedAt: Date.parse(savedAtUtc),
    subtitle: album.mainArtists.map((artist) => artist.name).join(', ') || undefined,
    link: ['/album', album.id],
  };
}
