# Bounded Contexts

## Shared Kernel

Responsible for storing cross-bounded-context terms, mostly value objects.

### UserId

Even if the property name is differ per bounded context (e.g. OwnerId, CollaboratorId), rules are not, so it's fine to simply reference this shared value object (almost) everywhere.

- Value: Guid

### TrackId

- Value: Guid

### ImageId

- Value: Guid

### ImageMetadata

- Width: Integer
- Height: Integer
- FileType: ImageFileType:
    - Value: String ("jpg", "jpeg", "png", "webp")

## Accounts BC

Responsible for user account lifecycle.

### User

A person who has an account in the system and can authenticate.

- Id: UserId (Value Object [SharedKernel](#shared-kernel))
- Username: String (ASP.NET Identity)
- PasswordHash: String (ASP.NET Identity)
- Email: String (ASP.NET Identity)
- Phone: String (ASP.NET Identity)
- Role: (ASP.NET Identity - "User", "Admin")
- EmailVerified: Boolean (ASP.NET Identity)
- PhoneVerified: Boolean (ASP.NET Identity)
- DisplayName: String
- BirthDate: DateTime
- SharesListeningActivity: Boolean (the people who follow them see what they listen to; off at first)
- Avatar: AvatarImage? (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId: ImageId (Value Object [SharedKernel](#shared-kernel))
- RefreshTokens: List<RefreshToken> (Infrastructure Entity, not part of the User aggregate):
    - Id: Guid
    - UserId: UserId (Value Object [SharedKernel](#shared-kernel))
    - TokenHash: String
    - CreatedAt: DateTime
    - ExpiresAt: DateTime
    - RevokedAt: DateTime?
    - ReplacedByTokenHash: String?
    - IsActive: Boolean (RevokedAt == null && ExpiresAt > DateTime.UtcNow)

Optional fields:
- RegisteredAt: DateTime (later add to ASP.NET Identity if necessary)
- UpdatedAt: DateTime (later add to Infrastructure if necessary)
- UserPreferences: store as a separate DB table, but better if stored in FrontEnd localStorage/cookies.

Optional entities:
- UserPlans: will be considered if there will be a Billing BC
- UserDevices: can be implemented as Infrastructure entity in the future

## Catalog BC

Responsible for defining and describing all musical content available in the system.

### Track

Individual audio recording.

- Id: TrackId (Value Object - [SharedKernel](#shared-kernel))
- Title: String
- Duration?: TimeSpan?
- ReleaseDate?: DateTime
- Explicit: Boolean
- TrackNumber: Integer
- IsPublished: Boolean
- AudioFileId?: AudioFileId (Value Object):
    - Value: Guid
- AlbumId: AlbumId (Value Object [Album](#album))
- MainArtists: List<ArtistId> (Value Object [Artist](#artist))
- FeaturedArtists: List<ArtistId> (Value Object [Artist](#artist))
- Genres: List<GenreId> (Aggregate Root [Genre](#genre))

### TrackLyrics

Lyrics of a track, plain or synced with it. Not part of Track, so that loading tracks doesn't load their lyrics.

- Id: TrackId (Value Object - [SharedKernel](#shared-kernel))
- IsSynced: Boolean (Either every line has a start time, or none has)
- Lines: List<LyricsLine> (Value Object):
    - Text: String
    - StartMs?: Integer
- Provider?: String (Where they were found by themselves; none when a person wrote them)

### LyricsSearch

What the automatic search for a track's lyrics remembers.

- Id: TrackId (Value Object - [SharedKernel](#shared-kernel))
- Attempts: Integer (How often nothing was found; the waits get longer: a day, a week, a month)
- NextAttemptAt?: DateTimeOffset (None once it stopped: the track is an instrumental, or a person removed its lyrics)

### Album

Collection of tracks.

- Id: AlbumId (Value Object):
    - Value: Guid
- Title: String
- ReleaseDate?: DateOnly
- IsPublished: Boolean
- Type: AlbumType (Smart Enum):
    - Value: String("Single", "EP", "Album")
- Cover: AlbumCoverImage (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId: ImageId? (Value Object [SharedKernel](#shared-kernel))
- MainArtists: List<ArtistId> (Value Object [Artist](#artist))

### Artist

Creator of tracks and albums.

- Id: ArtistId (Value Object):
    - Value: Guid
- Name: String
- Bio: String?
- IsVerified: Boolean
- Avatar: ArtistAvatarImage? (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId: ImageId? (Value Object [SharedKernel](#shared-kernel))
- Banner: ArtistBannerImage? (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId?: ImageId (Value Object [SharedKernel](#shared-kernel))
- Gallery: List<ArtistGalleryImage> (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId?: ImageId (Value Object [SharedKernel](#shared-kernel))

### Genre

Category of music.

- Id (GenreId) (Value Object):
    - Value: Guid
- Name: String
- Description: String?
- Cover: GenreCoverImage (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId?: ImageId (Value Object [SharedKernel](#shared-kernel))

### Mood

Emotional mood of music.

- Id (GenreId) (Value Object):
    - Value: Guid
- Name: String
- Cover: GenreCoverImage (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId: ImageId (Value Object [SharedKernel](#shared-kernel))

## Playlists BC

### Playlist

A user-defined collection of tracks.

- Id: PlaylistId (Value Object):
    - Value: Guid
- OwnerId: UserId (Value Object - [SharedKernel](#shared-kernel))
- Name: String
- Description: String?
- Cover: PlaylistCoverImage? (Value Object):
    - Metadata: ImageMetadata (Value Object [SharedKernel](#shared-kernel))
    - ImageId: ImageId (Value Object [SharedKernel](#shared-kernel))
- IsPublic: Boolean
- Tracks: List<PlaylistTrack> (Entity):
    - PRIMARY KEY: (PlaylistId, Position)
    - TrackId: TrackId (Value Object - [SharedKernel](#shared-kernel))
    - Position: Integer
    - AddedAt: DateTime

## Streaming BC

Responsible for media assets (audio & image), playback sessions, playback history, likes (User <-> Track interaction), stream statistics (as facts, not analytics).

### AudioAsset

- Id: AudioFileId (Value Object):
    - Value: Guid
- Duration: TimeSpan
- Format: AudioFormat (Smart Enum):
    - Value: String ("mp3")
- FileSizeInBytes: long
- IsReady: bool
- CreatedAt: DateTime

Additional (maybe will be added in the future):
- BitrateKbps: int
- SampleRateHz: int
- Channels: int
- Checksum: string
- StorageKey: string

### ImageAsset

- Id: ImageId (Value Object - [SharedKernel](#shared-kernel))
- Metadata: ImageMetadata (Value Object - [SharedKernel](#shared-kernel))
- IsReady: Boolean
- CreatedAt: DateTime

Additional (maybe will be added in the future):
- StorageKey: String

### PlaybackSession

- Id: PlaybackSessionId (Value Object):
    - Value: Guid
- UserId: UserId (Value Object - [SharedKernel](#shared-kernel))
- TrackId: TrackId? (Value Object - [SharedKernel](#shared-kernel))
- DeviceId: DeviceId (Value Object):
    - Value: Guid
- Context: PlaybackContext (Value Object):
    - Type: String
    - ExternalId: Guid?
- CurrentPositionMs: Integer
- IsPlaying: Boolean
- IsShuffled: Boolean
- RepeatMode: PlaybackRepeatMode (Enumeration):
    - Off,
    - All,
    - Track
- UpdatedAtUtc: DateTimeOffset
- ListenedMs: int (a track counts as played after 30 seconds)

### PlaybackHistoryEntry

- Id: PlaybackHistoryEntryId (Value Object):
    - Value: Guid
- UserId: UserId (Value Object - [SharedKernel](#shared-kernel))
- TrackId: TrackId (Value Object - [SharedKernel](#shared-kernel))
- Context: PlaybackContext (Value Object):
    - Type: String
    - ExternalId: Guid?
- PlayedAtUtc: DateTimeOffset

## Ingestion BC

Responsible for importing songs from external sources into the catalog. It owns no music data:
it asks Catalog and Streaming to do the work (shared module requests, run as the importing user)
and records what they produced, so an import can stop and continue at any step.

### ImportBatch

Everything one Save of the import form submitted.

- Id: ImportBatchId (Value Object):
    - Value: Guid
- RequestedBy: UserId (Value Object [SharedKernel](#shared-kernel))
- RequestedByRole: String ("admin", "creator")
- Status: ImportBatchStatus (Smart Enum):
    - Value: String ("queued", "running", "awaiting_publish", "completed", "cancelled")
- PublishAnywayRequested: Boolean
- CompletedAtUtc: DateTimeOffset?
- Artists: List<ArtistResolution> (Entity, key unique per batch):
    - Id: ResolutionKey (Value Object): normalized artist name
    - DisplayName: String
    - ExistingArtistId: Guid? / NewName: String?
    - CreatedArtistId: Guid?
- Albums: List<AlbumResolution> (Entity, key unique per batch):
    - Id: ResolutionKey (Value Object): normalized album title
    - DisplayName: String
    - ExistingAlbumId: Guid? / NewTitle: String? + NewMainArtistKeys: List<String>
    - WasPublished, NeedsCover, IsCoverLinked, IsUnpublished: Boolean
    - CoverSourceUrl: String? / CoverImageId: Guid?
    - CreatedAlbumId: Guid?
    - Status: AlbumImportStatus (Smart Enum): "pending", "ready", "published", "left_unpublished", "skipped"
- Items: List<ImportItem> (Entity):
    - Id: ImportItemId (Value Object): Guid
    - Position: Integer
    - Source: ImportSource (Value Object): Provider ("youtube"), ExternalId (video ID)
    - Title, MainArtistKeys, FeaturedArtistKeys, AlbumKey, IsExplicit, GenreIds, MoodIds
    - Status: ImportItemStatus (Smart Enum): "queued", "downloaded", "track_created", "converting", "ready", "failed", "skipped"
    - FailureReason: String?, Attempts: Integer, StatusChangedAt: DateTimeOffset
    - LocalFilePath: String?, TrackId: Guid?, AudioAssetId: Guid?

## Library BC

Responsible for what a user keeps: saved albums and playlists, and followed artists and users. It stores only
the ids; the API asks Catalog, Playlists and Accounts for the details, so what the user can't see is left out.

### SavedAlbum

- Id: SavedAlbumId (Value Object):
    - Value: Guid
- UserId: UserId (Value Object - [SharedKernel](#shared-kernel))
- AlbumId: AlbumId (Value Object, unique per user):
    - Value: Guid
- CreatedAtUtc: DateTimeOffset (when it was saved)

### SavedPlaylist

- Id: SavedPlaylistId (Value Object):
    - Value: Guid
- UserId: UserId (Value Object - [SharedKernel](#shared-kernel))
- PlaylistId: PlaylistId (Value Object, unique per user):
    - Value: Guid
- CreatedAtUtc: DateTimeOffset (when it was saved)

### FollowedArtist

- Id: FollowedArtistId (Value Object):
    - Value: Guid
- UserId: UserId (Value Object - [SharedKernel](#shared-kernel))
- ArtistId: ArtistId (Value Object, unique per user):
    - Value: Guid
- CreatedAtUtc: DateTimeOffset (when the user followed them)

### FollowedUser

- Id: FollowedUserId (Value Object):
    - Value: Guid
- UserId: UserId (Value Object - [SharedKernel](#shared-kernel), who follows)
- TargetUserId: UserId (Value Object - [SharedKernel](#shared-kernel), who is followed; unique per user, never themselves)
- CreatedAtUtc: DateTimeOffset (when the user followed them)

## Search BC

## Analytics BC

## Recommendations BC

## Social BC

# Context Map

[Upstream] -> [Downstream]

- Identity -> Catalog
- Identity -> Playlists
- Identity -> Library (integration events)
- Catalog -> Playlists
- Catalog -> Library
- Catalog -> Ingestion (module requests + integration events)
- Streaming -> Ingestion (module requests + integration events)
