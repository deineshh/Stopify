import {
  ImportAlbumOptionDto,
  ImportArtistOptionDto,
  ImportBatchDetailsDto,
  ImportPreviewDto,
  ImportPreviewItemDto,
} from '@data/api/ingestion.dtos';

export function previewItem(externalId: string, overrides: Partial<ImportPreviewItemDto> = {}): ImportPreviewItemDto {
  return {
    provider: 'youtube',
    externalId,
    url: `https://www.youtube.com/watch?v=${externalId}`,
    order: 0,
    title: `Song ${externalId}`,
    mainArtists: ['Aqua'],
    featuredArtists: [],
    albumTitle: 'Aquarium',
    releaseDate: null,
    durationSeconds: 215,
    thumbnailUrl: `https://i.ytimg.com/vi/${externalId}/hqdefault.jpg`,
    previousImport: null,
    ...overrides,
  };
}

export const OWN_ARTIST: ImportArtistOptionDto = { id: 'artist-aqua', name: 'Aqua', canUseAsMainArtist: true };
export const OTHER_ARTIST: ImportArtistOptionDto = { id: 'artist-other', name: 'Aqua Timez', canUseAsMainArtist: false };

export const OWN_ALBUM: ImportAlbumOptionDto = {
  id: 'album-aquarium',
  title: 'Aquarium',
  status: 'published',
  hasCover: true,
  canUse: true,
  mainArtistNames: ['Aqua'],
};

/** Two songs by Aqua on "Aquarium": the artist is found, the album isn't. */
export function readyPreview(overrides: Partial<ImportPreviewDto> = {}): ImportPreviewDto {
  return {
    previewId: 'preview-1',
    requestedBy: 'u1',
    status: 'ready',
    items: [previewItem('v1', { order: 0 }), previewItem('v2', { order: 1, title: 'Barbie Girl' })],
    errors: [],
    resolutions: {
      artists: [{ name: 'Aqua', match: 'matched', candidates: [OWN_ARTIST] }],
      albums: [{ title: 'Aquarium', match: 'missing', candidates: [] }],
    },
    ...overrides,
  };
}

export function batchDetails(overrides: Partial<ImportBatchDetailsDto> = {}): ImportBatchDetailsDto {
  return {
    id: 'batch-1',
    requestedBy: 'u1',
    status: 'running',
    publishAnywayRequested: false,
    createdAtUtc: '2026-11-22T10:00:00Z',
    completedAtUtc: null,
    albums: [
      { key: 'album-1', title: 'Aquarium', albumId: 'album-aquarium', isNew: true, status: 'pending', publishErrors: [] },
    ],
    items: [
      {
        id: 'item-1',
        position: 1,
        title: 'Song v1',
        albumKey: 'album-1',
        provider: 'youtube',
        externalId: 'v1',
        status: 'ready',
        failureReason: null,
        failureStage: null,
        failureErrors: [],
        attempts: 0,
        trackId: 't1',
      },
      {
        id: 'item-2',
        position: 2,
        title: 'Barbie Girl',
        albumKey: 'album-1',
        provider: 'youtube',
        externalId: 'v2',
        status: 'converting',
        failureReason: null,
        failureStage: null,
        failureErrors: [],
        attempts: 0,
        trackId: 't2',
      },
    ],
    ...overrides,
  };
}
