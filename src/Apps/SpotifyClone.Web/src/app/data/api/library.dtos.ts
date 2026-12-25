import { AlbumSummaryDto, ArtistSummaryDto, ImageMetadataDto, PlaylistSummaryDto, TrackSummaryDto } from './catalog.dtos';

export interface SavedAlbumDto {
  album: AlbumSummaryDto;
  savedAtUtc: string;
}

export interface SavedPlaylistDto {
  playlist: PlaylistSummaryDto;
  savedAtUtc: string;
}

export interface FollowedArtistDto {
  artist: ArtistSummaryDto;
  followedAtUtc: string;
}

export interface UserSummaryDto {
  id: string;
  displayName: string;
  avatar: ImageMetadataDto | null;
}

/** Somebody a user follows, or who follows them. */
export interface FollowedUserDto {
  user: UserSummaryDto;
  followedAtUtc: string;
}

/** What somebody the user follows plays right now, or has played last. */
export interface FollowedUserActivityDto {
  user: UserSummaryDto;
  track: TrackSummaryDto;
  playedAtUtc: string;
  isPlaying: boolean;
}
