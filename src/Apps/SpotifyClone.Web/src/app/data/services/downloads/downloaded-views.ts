import { MediaCard } from '../../models/catalog.models';
import { DownloadedCollection } from '../../models/download.models';
import { LibraryItem } from '../../models/library.models';

/** A downloaded album or playlist as a card, for when the API can't be asked for one. */
export function downloadToCard(collection: DownloadedCollection): MediaCard {
  const { kind, id, view } = collection;
  return {
    id,
    kind,
    title: view.title,
    cover: view.cover,
    shape: 'rounded',
    ...(collection.kind === 'album' ? { authors: collection.view.artists } : { text: ownerOf(collection) }),
  };
}

/** The same as a row of Your Library. */
export function downloadToLibraryItem(collection: DownloadedCollection, userId: string | undefined): LibraryItem {
  const { kind, id, addedAt, view } = collection;
  const item: LibraryItem = { id, kind, title: view.title, cover: view.cover, addedAt, link: [`/${kind}`, id] };
  if (collection.kind === 'album') {
    const { typeLabel, artists } = collection.view;
    return { ...item, albumType: typeLabel, subtitle: artists.map((artist) => artist.name).join(', ') };
  }
  const { ownerId, ownerName, collaborators, isPublic, description, hasCustomCover } = collection.view;
  return {
    ...item,
    subtitle: ownerName ?? undefined,
    owned: ownerId === userId,
    collaborative: collaborators.some((collaborator) => collaborator.id === userId),
    likedSongs: collection.likedSongs,
    isPublic,
    description,
    hasCustomCover,
  };
}

function ownerOf({ view }: DownloadedCollection & { kind: 'playlist' }): string[] {
  return view.ownerName ? [`By ${view.ownerName}`] : [];
}
