using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

/// <summary>Creates a draft track at the end of the album and returns its ID.</summary>
public sealed record CreateTrackModuleRequest(
    string Title,
    bool IsExplicit,
    Guid AlbumId,
    IReadOnlyList<Guid> MainArtistIds,
    IReadOnlyList<Guid> FeaturedArtistIds,
    IReadOnlyList<Guid> GenreIds,
    IReadOnlyList<Guid> MoodIds)
    : ICommand<Guid>;
