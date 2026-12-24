namespace SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

public sealed record SimilarTrackModuleDto(
    Guid TrackId,
    IReadOnlyList<Guid> MainArtistIds,
    int Score);
