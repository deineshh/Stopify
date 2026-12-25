import { AlbumSummaryDto, ArtistSummaryDto, ImageMetadataDto, PlaylistSummaryDto } from './catalog.dtos';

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
