import { AlbumSummaryDto, ArtistSummaryDto, PlaylistSummaryDto } from './catalog.dtos';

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
