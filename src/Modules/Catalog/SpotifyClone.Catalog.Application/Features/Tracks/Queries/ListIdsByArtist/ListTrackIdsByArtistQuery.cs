using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByArtist;

/// <summary>All the published Tracks of an Artist (as a main Artist), the last released first.</summary>
public sealed record ListTrackIdsByArtistQuery(
    Guid ArtistId)
    : IQuery<ArtistTrackIdList>;
