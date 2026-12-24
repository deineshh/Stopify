namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries;

public sealed record ArtistTrackIdList(
    IReadOnlyList<Guid> TrackIds);
