namespace SpotifyClone.Streaming.Application.Features.Downloads.Queries;

/// <summary>The HLS playlist of a Track in one quality. It lists the files to download.</summary>
public sealed record TrackDownload(
    Guid TrackId,
    string HlsUrl);
