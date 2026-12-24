import { AlbumSummaryDto, ArtistSummaryDto } from './catalog.dtos';

export interface SavedAlbumDto {
  album: AlbumSummaryDto;
  savedAtUtc: string;
}

export interface FollowedArtistDto {
  artist: ArtistSummaryDto;
  followedAtUtc: string;
}
