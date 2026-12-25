# API Routes

Base URL: `/api/v1`

## Accounts Module

### Authentication

| Method | Endpoint                  | Description                       | Request Body                | Response                     |
| :----- | :------------------------ | :-------------------------------- | :-------------------------- | :--------------------------- |
| `POST` | `/accounts/auth/register` | Register a new user account       | `RegisterUserRequest`       | `RegisterUserResponse`       |
| `POST` | `/accounts/auth/login`    | Log in and obtain tokens          | `LoginUserRequest`          | `LoginUserResponse`          |
| `POST` | `/accounts/auth/logout`   | Log out and revoke current tokens | `LogoutUserRequest`         | `LogoutUserResponse`         |
| `POST` | `/auth/logout/everywhere` | Log out on all devices            | -                           | -                            |
| `POST` | `/accounts/auth/refresh`  | Rotate refresh token              | `RotateRefreshTokenRequest` | `RotateRefreshTokenResponse` |
| `POST` | `/accounts/auth/revoke`   | Revoke a refresh token            | `RevokeRefreshTokenRequest` | `RevokeRefreshTokenResponse` |

### Verification

| Method | Endpoint                              | Description                     | Request Body                       | Response                            |
| :----- | :------------------------------------ | :------------------------------ | :--------------------------------- | :---------------------------------- |
| `POST` | `/accounts/verification/email/send`   | Send email verification code    | `SendEmailVerificationCodeRequest` | `SendEmailVerificationCodeResponse` |
| `POST` | `/accounts/verification/email/verify` | Verify email with code          | `VerifyUserEmailRequest`           | `VerifyUserEmailResponse`           |
| `POST` | `/accounts/verification/phone/send`   | Send phone verification code    | `SendPhoneVerificationCodeRequest` | `SendPhoneVerificationCodeResponse` |
| `POST` | `/accounts/verification/phone/verify` | Verify phone with code          | `VerifyUserPhoneRequest`           | `VerifyUserPhoneResponse`           |
| `GET`  | `/accounts/verification/status`       | Get current verification status | -                                  | `GetUserVerificationStatusResponse` |

### User Profile (Me)

| Method  | Endpoint                    | Description                        | Request Body                   | Response                        |
| :------ | :-------------------------- | :--------------------------------- | :----------------------------- | :------------------------------ |
| `GET`   | `/accounts/me`              | Get current user's private profile | -                              | `GetCurrentUserProfileResponse` |
| `PATCH` | `/accounts/me/username`     | Change username                    | `ChangeUserNameRequest`        | `ChangeUserNameResponse`        |
| `PATCH` | `/accounts/me/password`     | Change password                    | `ChangeUserPasswordRequest`    | `ChangeUserPasswordResponse`    |
| `PATCH` | `/accounts/me/display-name` | Change display name                | `ChangeUserDisplayNameRequest` | `ChangeUserDisplayNameResponse` |
| `PATCH` | `/accounts/me/avatar`       | Change avatar image                | `ChangeUserAvatarRequest`      | `ChangeUserAvatarResponse`      |
| `PATCH` | `/accounts/me/email`        | Change email address               | `ChangeUserEmailRequest`       | `ChangeUserEmailResponse`       |
| `PATCH` | `/accounts/me/phone`        | Change phone number                | `ChangeUserPhoneNumberRequest` | `ChangeUserPhoneNumberResponse` |
| `PUT`   | `/users/{id}/privacy`       | Share what one listens to, or not  | `EditUserPrivacyRequest`       | -                               |

### Users (Public)

| Method   | Endpoint                   | Description                 | Request Body               | Response                       |
| :------- | :------------------------- | :-------------------------- | :------------------------- | :----------------------------- |
| `GET`    | `/accounts/users/{userId}` | Get a user's public profile | -                          | `GetUserPublicProfileResponse` |
| `GET`    | `/accounts/users`          | List users (Admin/Search)   | `ListUsersRequest` (Query) | `ListUsersResponse`            |
| `DELETE` | `/accounts/users/{userId}` | Delete a user (Admin)       | -                          | `DeleteUsersResponse`          |

---

## Catalog Module

### Tracks

| Method   | Endpoint                                | Description                  | Request Body                        | Response                             |
| :------- | :-------------------------------------- | :--------------------------- | :---------------------------------- | :----------------------------------- |
| `POST`   | `/tracks`                               | Create a new track           | `CreateTrackRequest`                | `CreateTrackResponse`                |
| `GET`    | `/tracks/{id}`                          | Get track details            | -                                   | `TrackDetails`                       |
| `GET`    | `/tracks/batch?ids={id}&ids={id}`       | Get up to 100 tracks, in order | -                                 | `TrackSummary[]`                     |
| `GET`    | `/tracks/{id}/related?limit={n}`        | List similar tracks          | -                                   | `TrackSummary[]`                     |
| `DELETE` | `/tracks/{id}`                          | Delete a track               | -                                   | -                                    |
| `POST`   | `/tracks/unlink-audio-file`             | Unlink track from audio file | -                                   | -                                    |
| `PATCH`  | `/tracks/{id}/title`                    | Correct track title          | `CorrectTrackTitleRequest`          | -                                    |
| `POST`   | `/tracks/{id}/explicit`                 | Mark track as explicit       | -                                   | -                                    |
| `DELETE` | `/tracks/{id}/explicit`                 | Unmark track as explicit     | -                                   | -                                    |
| `GET`    | `/tracks/{id}/lyrics`                   | Get lyrics, 204 if none      | -                                   | `TrackLyricsDetails`                 |
| `PUT`    | `/tracks/{id}/lyrics`                   | Add or replace lyrics        | `UpdateTrackLyricsRequest`          | -                                    |
| `DELETE` | `/tracks/{id}/lyrics`                   | Delete lyrics                | -                                   | -                                    |
| `GET`    | `/tracks/{id}/lyrics/suggestion`        | Look lyrics up, 204 if none  | -                                   | `LyricsSuggestion`                   |
| `GET`    | `/tracks/batch/lyrics?ids={id}&ids={id}` | Lyrics of up to 100 tracks  | -                                   | `TrackLyricsDetails[]`               |

### Albums

| Method   | Endpoint                                | Description                   | Request Body                      | Response                            |
| :------- | :-------------------------------------- | :---------------------------- | :-------------------------------- | :---------------------------------- |
| `POST`   | `/albums`                               | Create album                  | `CreateAlbumRequest`              | `CreateAlbumResponse`               |
| `GET`    | `/albums/{id}`                          | Get album details             | -                                 | `AlbumDetails`                      |
| `DELETE` | `/albums/{id}`                          | Delete an album               | -                                 | -                                   |
| `PUT`    | `/albums/{id}/cover`                    | Link album to new cover image | `LinkAlbumToNewCoverImageRequest` | -                                   |
| `POST`   | `/albums/{id}/publish`                  | Publish album                 | `PublishAlbumRequest`             | -                                   |
| `DELETE` | `/albums/{id}/publish`                  | Unpublish album               | `UnpublishAlbumRequest`           | -                                   |
| `POST`   | `/albums/{id}/tracks`                   | Add track to album            | `AddTrackToAlbumRequest`          | -                                   |
| `DELETE` | `/albums/{id}/tracks/{trackId}`         | Remove track from album       | `RemoveTrackFromAlbumRequest`     | -                                   |
| `POST`   | `/albums/{id}/tracks/{tId}/move`        | Move track in album           | `MoveTrackInAlbumRequest`         | -                                   |
| `PATCH`  | `/albums/{id}/title`                    | Correct album title           | `CorrectAlbumTitleRequest`        | -                                   |
| `PATCH`  | `/albums/{id}/release`                  | Reschedule album release      | `RescheduleAlbumReleaseRequest`   | -                                   |

### Artists

| Method   | Endpoint                                | Description                      | Request Body                      | Response                     |
| :------- | :-------------------------------------- | :-------------------------       | :-------------------------------- | :--------------------------- |
| `POST`   | `/artists`                              | Create a new artist              | `CreateArtistRequest`             | `CreateArtistResponse`       |
| `GET`    | `/artists/{id}`                         | Get artist details               | -                                 | `ArtistDetails`              |
| `GET`    | `/artists/popular?limit={n}`            | List the artists played the most | -                                 | `ArtistSummary[]`            |
| `GET`    | `/artists/{id}/top-tracks?limit={n}`    | List artist's most played tracks | -                                 | `TrackSummary[]`             |
| `GET`    | `/artists/{id}/albums`                  | List artist's albums             | -                                 | `ArtistAlbumsList`           |
| `PUT`    | `/artists/{id}/avatar`                  | Link artist to new avatar        | `LinkArtistToNewAvatarRequest`    | -                            |
| `DELETE` | `/artists/{id}/avatar`                  | Unlink artist from avatar        | -                                 | -                            |
| `PUT`    | `/artists/{id}/banner`                  | Link artist to new banner        | `LinkArtistToNewBannerRequest`    | -                            |
| `DELETE` | `/artists/{id}/banner`                  | Unlink artist from banner        | -                                 | -                            |
| `DELETE` | `/artists/{id}`                         | Ban an artist                    | -                                 | -                            |
| `POST`   | `/artists/{id}/unban`                   | Unban an artist                  | -                                 | -                            |
| `POST`   | `/artists/{id}/verify`                  | Verify an artist                 | -                                 | -                            |
| `DELETE` | `/artists/{id}/verify`                  | Unverify an artist               | -                                 | -                            |
| `PUT`    | `/artists/{id}`                         | Edit artist profile info         | `EditArtistProfileRequest`        | -                            |
| `POST`   | `/artists/{id}/gallery`                 | Add gallery image to artist      | `AddGalleryImageToArtistRequest`  | -                            |
| `DELETE` | `/artists/{id}/gallery/{imageId}`       | Remove gallery image from artist | -                                 | -                            |

### Genres

| Method   | Endpoint                                | Description              | Request Body                    | Response                         |
| :------- | :-------------------------------------- | :----------------------- | :------------------------------ | :------------------------------- |
| `POST`   | `/genres`                               | Create a new genre       | `CreateGenreRequest`            | `CreateGenreResponse`            |
| `GET`    | `/genres`                               | List genres              | -                               | `GenreList`                      |
| `GET`    | `/genres/{id}`                          | Get genre details        | -                               | `GenreDetails`                   |
| `GET`    | `/genres/{id}/top-tracks?limit={n}`     | List most played tracks  | -                               | `TrackSummary[]`                 |
| `DELETE` | `/genres/{id}`                          | Delete a genre           | -                               | -                                |
| `PATCH`  | `/genres/{id}/name`                     | Rename genre             | `RenameGenreRequest`            | -                                |
| `PATCH`  | `/genres/{id}/description`              | Update genre description | `UpdateGenreDescriptionRequest` | -                                |
| `PUT`    | `/genres/{id}/cover`                    | Link genre to new cover  | `LinkGenreToNewCoverRequest`    | -                                |

### Moods

| Method   | Endpoint                                | Description              | Request Body                    | Response                         |
| :------- | :-------------------------------------- | :----------------------- | :------------------------------ | :------------------------------- |
| `POST`   | `/moods`                                | Create a new mood        | `CreateMoodRequest`             | `CreateMoodResponse`             |
| `GET`    | `/moods`                                | List moods               | -                               | `MoodList`                       |
| `GET`    | `/moods/{id}`                           | Get mood details         | -                               | `MoodDetails`                    |
| `GET`    | `/moods/{id}/top-tracks?limit={n}`      | List most played tracks  | -                               | `TrackSummary[]`                 |
| `DELETE` | `/moods/{id}`                           | Delete a mood            | -                               | -                                |
| `PATCH`  | `/moods/{id}/name`                      | Rename mood              | `RenameMoodRequest`             | -                                |
| `PATCH`  | `/moods/{id}/description`               | Update mood description  | `UpdateMoodDescriptionRequest`  | -                                |
| `PUT`    | `/moods/{id}/cover`                     | Link mood to new cover   | `LinkMoodToNewCoverRequest`     | -                                |

---

## Playlists Module

### Playlist Management

| Method   | Endpoint                              | Description                          | Request Body                       | Response                            |
| :------- | :------------------------------------ | :----------------------------------- | :--------------------------------- | :---------------------------------- |
| `GET`    | `/playlists/{playlistId}`             | Get playlist details                 | -                                  | `GetPlaylistDetailsResponse`        |
| `POST`   | `/playlists`                          | Create a new playlist                | `CreatePlaylistRequest`            | `CreatePlaylistResponse`            |
| `DELETE` | `/playlists/{playlistId}`             | Delete a playlist                    | -                                  | `DeletePlaylistResponse`            |
| `PATCH`  | `/playlists/{playlistId}/name`        | Rename playlist                      | `RenamePlaylistRequest`            | `RenamePlaylistResponse`            |
| `PATCH`  | `/playlists/{playlistId}/description` | Change description                   | `ChangePlaylistDescriptionRequest` | `ChangePlaylistDescriptionResponse` |
| `PATCH`  | `/playlists/{playlistId}/visibility`  | Update public/private status         | `UpdatePlaylistVisibilityRequest`  | `UpdatePlaylistVisibilityResponse`  |
| `PUT`    | `/playlists/{playlistId}/cover`       | Change cover image                   | `ChangePlaylistCoverRequest`       | `ChangePlaylistCoverResponse`       |
| `DELETE` | `/playlists/{playlistId}/cover`       | Remove custom cover image            | -                                  | -                                   |
| `GET`    | `/playlists/me`                       | List current user's playlists        | `ListUserPlaylistsRequest` (Query) | `ListUserPlaylistsResponse`         |
| `GET`    | `/playlists/users/{userId}`           | List another user's public playlists | `ListUserPlaylistsRequest` (Query) | `ListUserPlaylistsResponse`         |

### Playlist Tracks

| Method   | Endpoint                                   | Description                | Request Body                     | Response                          |
| :------- | :----------------------------------------- | :------------------------- | :------------------------------- | :-------------------------------- |
| `POST`   | `/playlists/{playlistId}/tracks`           | Add track to playlist      | `AddTrackToPlaylistRequest`      | `AddTrackToPlaylistResponse`      |
| `POST`   | `/playlists/{playlistId}/tracks/batch`     | Add several tracks         | `AddTracksToPlaylistRequest`     | `AddTracksToPlaylistResponse`     |
| `DELETE` | `/playlists/{playlistId}/tracks/{trackId}` | Remove track from playlist | `RemoveTrackFromPlaylistRequest` | `RemoveTrackFromPlaylistResponse` |
| `PUT`    | `/playlists/{playlistId}/tracks/reorder`   | Reorder tracks             | `ReorderPlaylistTracksRequest`   | `ReorderPlaylistTracksResponse`   |

---

## Streaming Module

### Playback

| Method  | Endpoint                       | Description              | Request Body                    | Response                         |
| :------ | :----------------------------- | :----------------------- | :------------------------------ | :------------------------------- |
| `POST`  | `/streaming/playback/start`    | Start playback session   | `StartPlaybackRequest`          | `StartPlaybackResponse`          |
| `POST`  | `/streaming/playback/end`      | End playback session     | `EndPlaybackRequest`            | `EndPlaybackResponse`            |
| `PATCH` | `/streaming/playback/position` | Update playback progress | `UpdatePlaybackPositionRequest` | `UpdatePlaybackPositionResponse` |
| `GET`   | `/streaming/playback/session`  | Get current session info | -                               | `GetPlaybackSessionResponse`     |
| `POST`  | `/me/playback/play`            | Play an `album`, `playlist`, `artist`, `genre`, `mood`, `radio` (songs similar to a track), `mix` (made for the user) or `search`. `trackIds` is the order of a sorted playlist, or what a search found | `StartPlaybackRequest` | `StartPlaybackResponse` |
| `GET`   | `/me/playback/devices`         | List the user's devices that are online | - | `DeviceSummary[]` |
| `PUT`   | `/me/playback/device`          | Go on playing on another device (or this one) | `TransferPlaybackRequest` | `TransferPlaybackResponse` |
| `POST`  | `/me/playback/queue/batch`     | Add several tracks to the queue | `AddTracksToPlaybackQueueRequest` | - |
| `POST`  | `/me/playback/control`         | Remote control: tell the device that's playing what to do | `ControlPlaybackRequest` | - |
| `PUT`   | `/me/playback/volume`          | Say how loud this device is, for the others to show | `ReportDeviceVolumeRequest` | - |
| `POST`  | `/me/playback/next`            | Play the next track, or jump ahead to one in the queue | `SkipToNextTrackRequest` | `SkipToTrackResponse` |

A device listens to the SignalR hub `/hubs/streaming`: `ReceiveStartPlayback`, `ReceiveStopPlayback` and `ReceivePlaybackControl` tell it what to do; `ReceivePlaybackChanged` and `ReceiveDevicesChanged` say that there's something new to show; `ReceiveLogout` says that the user has logged out everywhere.

### History & Likes

| Method   | Endpoint                            | Description                               | Request Body                     | Response                   |
| :------- | :---------------------------------- | :---------------------------------------- | :------------------------------- | :------------------------- |
| `GET`    | `/me/playback/history`              | List recently played albums, playlists and artists | Pagination (Query)      | `RecentlyPlayedResponse[]` |
| `POST`   | `/me/playback/history`              | Record what a device played without a connection | `RecordOfflinePlaysRequest` | - |
| `GET`    | `/me/top/tracks?limit={n}`          | List most played tracks of the last four weeks | -                           | `TrackSummary[]`           |
| `GET`    | `/me/top/artists?limit={n}`         | List most played artists of the last four weeks | -                          | `ArtistSummary[]`          |
| `POST`   | `/streaming/likes/tracks/{trackId}` | Like a track                              | -                                | `LikeTrackResponse`        |
| `DELETE` | `/streaming/likes/tracks/{trackId}` | Unlike a track                            | -                                | `UnlikeTrackResponse`      |
| `GET`    | `/streaming/likes/tracks`           | List liked tracks                         | `ListLikedTracksRequest` (Query) | `ListLikedTracksResponse`  |

### Downloads

Only for Premium (403 `Download.PremiumRequired` without it). A device downloads the files that a track's playlist lists.

| Method | Endpoint                                             | Description                                                    | Request Body | Response            |
| :----- | :--------------------------------------------------- | :------------------------------------------------------------- | :----------- | :------------------ |
| `GET`  | `/me/downloads/tracks?ids={id}&ids={id}&quality={q}` | Get the playlists of up to 100 tracks, `normal` or `high`      | -            | `TrackDownloadList` |

### Media Assets (Internal/Admin)

| Method | Endpoint                  | Description        | Request Body              | Response                   |
| :----- | :------------------------ | :----------------- | :------------------------ | :------------------------- |
| `POST` | `/streaming/assets/audio` | Upload audio asset | `UploadAudioAssetRequest` | `UploadAudioAssetResponse` |
| `POST` | `/streaming/assets/image` | Upload image asset | `UploadImageAssetRequest` | `UploadImageAssetResponse` |

---

## Discovery & Browse Module

_Endpoints responsible for the "Home" page and content discovery._

### Browse

| Method | Endpoint                                    | Description                             | Request Body | Response                       |
| :----- | :------------------------------------------ | :-------------------------------------- | :----------- | :----------------------------- |
| `GET`  | `/browse/new-releases`                      | Get list of new album/single releases   | -            | `GetNewReleasesResponse`       |
| `GET`  | `/browse/featured-playlists`                | Get editor's picks (featured playlists) | -            | `GetFeaturedPlaylistsResponse` |
| `GET`  | `/browse/categories`                        | List all categories (Mood, Party, Rock) | -            | `GetCategoriesResponse`        |
| `GET`  | `/browse/categories/{categoryId}`           | Get single category details             | -            | `GetCategoryResponse`          |
| `GET`  | `/browse/categories/{categoryId}/playlists` | Get playlists for a specific category   | -            | `GetCategoryPlaylistsResponse` |

### Made for the user

Part of the Streaming module: it knows what the user listens to. New ones every day.

| Method | Endpoint                               | Description                                              | Request Body | Response         |
| :----- | :------------------------------------- | :------------------------------------------------------- | :----------- | :--------------- |
| `GET`  | `/me/mixes`                            | List daily mixes, songs on repeat and songs to discover  | -            | `MixResponse[]`  |
| `GET`  | `/me/mixes/{id}`                       | Get a mix with its songs                                 | -            | `GetMixResponse` |
| `GET`  | `/me/recommendations/albums?limit={n}` | List albums the user might like                          | -            | `AlbumSummary[]` |

### Recommendations

| Method | Endpoint                                 | Description                                                       | Request Body                        | Response                         |
| :----- | :--------------------------------------- | :---------------------------------------------------------------- | :---------------------------------- | :------------------------------- |
| `GET`  | `/recommendations`                       | Generate recommendations based on seeds (genres, artists, tracks) | `GetRecommendationsRequest` (Query) | `GetRecommendationsResponse`     |
| `GET`  | `/recommendations/available-genre-seeds` | Get list of available genres for seeding                          | -                                   | `GetAvailableGenreSeedsResponse` |

---

## User Library Module

_Endpoints for managing the user's personal collection (Saved Albums, Saved Playlists, Followed Artists)._

### Saved Albums

| Method   | Endpoint               | Description                             | Request Body                      | Response                   |
| :------- | :--------------------- | :-------------------------------------- | :-------------------------------- | :------------------------- |
| `GET`    | `/me/albums`           | List the user's saved albums            | Pagination (Query)                | `SavedAlbumResponse[]`     |
| `PUT`    | `/me/albums/{albumId}` | Save an album to library                | -                                 | -                          |
| `DELETE` | `/me/albums/{albumId}` | Remove an album from library            | -                                 | -                          |
| `GET`    | `/me/albums/contains`  | Check if user has saved specific albums | `CheckSavedAlbumsRequest` (Query) | `CheckSavedAlbumsResponse` |

### Saved Playlists

| Method   | Endpoint                            | Description                      | Request Body       | Response                  |
| :------- | :---------------------------------- | :------------------------------- | :----------------- | :------------------------ |
| `GET`    | `/me/playlists/saved`               | List the user's saved playlists  | Pagination (Query) | `SavedPlaylistResponse[]` |
| `PUT`    | `/me/playlists/saved/{playlistId}`  | Save a playlist to library       | -                  | -                         |
| `DELETE` | `/me/playlists/saved/{playlistId}`  | Remove a playlist from library   | -                  | -                         |

### Followed Artists

| Method   | Endpoint                           | Description                            | Request Body                          | Response                       |
| :------- | :--------------------------------- | :------------------------------------- | :------------------------------------ | :----------------------------- |
| `GET`    | `/me/following/artists`            | List the artists the user follows      | Pagination (Query)                    | `FollowedArtistResponse[]`     |
| `PUT`    | `/me/following/artists/{artistId}` | Follow an artist                       | -                                     | -                              |
| `DELETE` | `/me/following/artists/{artistId}` | Unfollow an artist                     | -                                     | -                              |
| `GET`    | `/me/following/artists/contains`   | Check if user follows specific artists | `CheckFollowedArtistsRequest` (Query) | `CheckFollowedArtistsResponse` |
| `GET`    | `/me/following/artists/releases`   | What they released in the last 90 days | Pagination (Query)                    | `AlbumSummary[]`               |

### Followed Users

| Method   | Endpoint                       | Description                    | Request Body       | Response                 |
| :------- | :----------------------------- | :----------------------------- | :----------------- | :----------------------- |
| `GET`    | `/users/{userId}/following`    | List the users somebody follows | Pagination (Query) | `FollowedUserResponse[]` |
| `GET`    | `/users/{userId}/followers`    | List the followers of a user   | Pagination (Query) | `FollowedUserResponse[]` |
| `PUT`    | `/me/following/users/{userId}` | Follow a user                  | -                  | -                        |
| `DELETE` | `/me/following/users/{userId}` | Unfollow a user                | -                  | -                        |
| `GET`    | `/me/following/users/activity` | What they play right now or played last, if they share it | - | `FollowedUserActivityResponse[]` |

---

## Extended Streaming (Player & Queue)

_Additions to the Streaming module for real-time playback control._

### Player State & Queue

| Method | Endpoint              | Description                                  | Request Body                   | Response                   |
| :----- | :-------------------- | :------------------------------------------- | :----------------------------- | :------------------------- |
| `GET`  | `/me/player`          | Get information about current playback state | -                              | `GetPlaybackStateResponse` |
| `GET`  | `/me/player/queue`    | Get the user's current playback queue        | -                              | `GetQueueResponse`         |
| `POST` | `/me/player/queue`    | Add an item to the end of the queue          | `AddToQueueRequest` (Uri/Id)   | -                          |
| `PUT`  | `/me/player/shuffle`  | Toggle shuffle mode                          | `ToggleShuffleRequest` (State) | -                          |
| `PUT`  | `/me/player/repeat`   | Set repeat mode (off/track/context)          | `SetRepeatModeRequest` (State) | -                          |
| `POST` | `/me/player/next`     | Skip to next track                           | -                              | -                          |
| `POST` | `/me/player/previous` | Skip to previous track                       | -                              | -                          |

---

## Search Module (Refined)

| Method   | Endpoint          | Description                                               | Request Body                   | Response                |
| :------- | :---------------- | :-------------------------------------------------------- | :----------------------------- | :---------------------- |
| `GET`    | `/search`         | Main search endpoint (tracks, albums, artists, playlists) | `SearchRequest` (Query, Types) | `SearchResponse`        |
| `GET`    | `/search/suggest` | Autocomplete suggestions for search bar                   | `SearchSuggestRequest` (Query) | `SearchSuggestResponse` |
| `DELETE` | `/search/recent`  | Clear recent search history                               | -                              | -                       |
| `POST`   | `/search/reindex` | Rebuild the search index in the background (Admin)        | -                              | -                       |

---

## Social Module (Future)

| Method   | Endpoint                           | Description        | Request Body | Response |
| :------- | :--------------------------------- | :----------------- | :----------- | :------- |
| `POST`   | `/social/follow/user/{userId}`     | Follow a user      | -            | -        |
| `DELETE` | `/social/follow/user/{userId}`     | Unfollow a user    | -            | -        |

---

## Ingestion Module

_Imports songs from YouTube. Admin and Creator only. Live progress: SignalR hub `/hubs/ingestion` (`ImportPreviewUpdated`, `ImportBatchUpdated`)._

| Method | Endpoint                                   | Description                                                          | Request Body                     | Response                     |
| :----- | :----------------------------------------- | :------------------------------------------------------------------- | :------------------------------- | :--------------------------- |
| `POST` | `/imports/previews`                        | Read YouTube video/playlist links in the background                  | `StartImportPreviewRequest`      | `StartImportPreviewResponse` |
| `GET`  | `/imports/previews/{previewId}`            | Songs read so far, duplicate warnings, name matches                  | -                                | `ImportPreviewDetails`       |
| `POST` | `/imports/resolutions`                     | Match artist names and album titles against the catalog              | `ResolveImportReferencesRequest` | `ImportReferenceResolutions` |
| `GET`  | `/imports/lookup/artists`                  | Artist picker options for the import form                            | `SearchImportOptionsRequest` (Query) | `ImportArtistOption[]`   |
| `GET`  | `/imports/lookup/albums`                   | Album picker options, including the user's drafts                    | `SearchImportOptionsRequest` (Query) | `ImportAlbumOption[]`    |
| `POST` | `/imports`                                 | Save the import form and start importing                             | `CreateImportBatchRequest`       | `CreateImportBatchResponse`  |
| `GET`  | `/imports`                                 | The current user's imports (paginated, `X-Pagination` header)        | `ImportBatchFilterParams` (Query) | `ImportBatchSummary[]`      |
| `GET`  | `/imports/{batchId}`                       | An import with the state of every album and song                     | -                                | `ImportBatchDetails`         |
| `POST` | `/imports/{batchId}/items/{itemId}/retry`  | Start a failed song over                                             | -                                | -                            |
| `POST` | `/imports/{batchId}/publish`               | Publish without the failed songs                                     | -                                | -                            |
| `POST` | `/imports/{batchId}/cancel`                | Cancel before anything was created in the catalog                    | -                                | -                            |

---

## Backoffice / Admin Panel

_Routes accessible only to users with 'Admin' or 'Moderator' roles._

### Dashboard

| Method | Endpoint                 | Description                                          | Request Body | Response                    |
| :----- | :----------------------- | :--------------------------------------------------- | :----------- | :-------------------------- |
| `GET`  | `/admin/stats/dashboard` | Get high-level system stats (DAU, MAU, Stream Count) | -            | `GetDashboardStatsResponse` |
| `GET`  | `/admin/stats/streaming` | Get real-time streaming metrics                      | -            | `GetStreamingStatsResponse` |

### User Management

| Method | Endpoint                      | Description                                       | Request Body                        | Response                  |
| :----- | :---------------------------- | :------------------------------------------------ | :---------------------------------- | :------------------------ |
| `GET`  | `/admin/users`                | Advanced user search and filtering                | `AdminListUsersRequest`             | `AdminListUsersResponse`  |
| `POST` | `/admin/users/{userId}/ban`   | Ban/Suspend a user account                        | `BanUserRequest` (Reason, Duration) | `BanUserResponse`         |
| `POST` | `/admin/users/{userId}/unban` | Restore a suspended user                          | -                                   | -                         |
| `PUT`  | `/admin/users/{userId}/role`  | Make a user a listener, creator or admin          | `ChangeUserRoleRequest`             | -                         |

### Catalog Management

| Method   | Endpoint                                   | Description                                      | Request Body                | Response                 |
| :------- | :----------------------------------------- | :----------------------------------------------- | :-------------------------- | :----------------------- |
| `POST`   | `/admin/catalog/categories`                | Create a new Browse Category                     | `CreateCategoryRequest`     | `CreateCategoryResponse` |
| `PUT`    | `/admin/catalog/categories/{categoryId}`   | Update category details                          | `UpdateCategoryRequest`     | `UpdateCategoryResponse` |
| `POST`   | `/admin/catalog/featured`                  | Set featured items for Home page                 | `SetFeaturedContentRequest` | -                        |
| `POST`   | `/admin/catalog/artists/{artistId}/verify` | Manually verify an artist                        | -                           | -                        |
| `DELETE` | `/admin/catalog/takedown`                  | DMCA/Copyright takedown (Hides content globally) | `ContentTakedownRequest`    | -                        |
