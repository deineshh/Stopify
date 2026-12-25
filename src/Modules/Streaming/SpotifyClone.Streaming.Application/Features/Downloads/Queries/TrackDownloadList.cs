namespace SpotifyClone.Streaming.Application.Features.Downloads.Queries;

/// <param name="Tracks">The Tracks that can be downloaded.</param>
/// <param name="ValidUntilUtc">
/// Until when a device may play them without asking again whether the User still has Premium.
/// </param>
public sealed record TrackDownloadList(
    IReadOnlyList<TrackDownload> Tracks,
    DateTimeOffset ValidUntilUtc);
