import { AlbumSummaryDto, ArtistSummaryDto, ImageMetadataDto, PlaylistSummaryDto, TrackSummaryDto } from './catalog.dtos';

/** Contexts the API can build a queue from. A radio's id is the song it's made from. */
export type PlaybackContextType = 'album' | 'playlist' | 'artist' | 'genre' | 'mood' | 'radio' | 'mix' | 'search';

export interface StartPlaybackRequestDto {
  deviceId: string;
  contextType: PlaybackContextType;
  /** Null for a search. */
  contextExternalId: string | null;
  /** A search needs one. */
  startTrackId: string | null;
  /** Only for a search: what it found, in order. */
  trackIds?: readonly string[];
}

/** Returned by play, next and previous. `trackId` is null when there is nothing (more) to play. */
export interface PlaybackStreamDto {
  /** Relative to the site, e.g. `/audio/{assetId}/media_0.m3u8` (free) or `master.m3u8` (premium). */
  hlsUrl: string | null;
  dashUrl: string | null;
  startPositionMs: number | null;
  trackId: string | null;
}

/** One of the user's devices that is online. */
export interface DeviceDto {
  id: string;
  name: string;
  type: 'computer' | 'smartphone' | 'tablet';
  /** The playback session is there. */
  isActive: boolean;
  /** 0–100; null when it can't be changed from a player (iPhones). */
  volume: number | null;
}

export interface PlaybackSessionDto {
  id: string;
  userId: string;
  trackId: string | null;
  deviceId: string;
  contextType: string;
  contextExternalId: string | null;
  /** Where the song was when the session changed last. */
  currentPositionMs: number;
  /** How long ago that was: while it plays, the song is this much further by now. */
  msSinceUpdate: number;
  isPlaying: boolean;
  isShuffled: boolean;
  /** `Off`, `All` or `Track`. */
  repeatMode: string;
  updatedAtUtc: string;
}

export interface PlaybackQueueDto {
  currentTrack: TrackSummaryDto | null;
  tracksInQueue: TrackSummaryDto[];
}

export interface MixDto {
  /** Stays the same when the songs change. */
  id: string;
  type: 'Daily' | 'OnRepeat' | 'Discover';
  /** Counts the mixes of the same type, from 1. */
  number: number;
  /** Some of the artists in it. */
  artists: ArtistSummaryDto[];
  cover: ImageMetadataDto | null;
}

export interface MixDetailsDto extends Pick<MixDto, 'id' | 'type' | 'number'> {
  tracks: TrackSummaryDto[];
}

/** An album, a playlist or an artist the user played from, as `contextType` says; the other ones are null. */
export interface RecentlyPlayedDto {
  contextType: Extract<PlaybackContextType, 'album' | 'playlist' | 'artist'>;
  playedAtUtc: string;
  album: AlbumSummaryDto | null;
  playlist: PlaylistSummaryDto | null;
  artist: ArtistSummaryDto | null;
}
