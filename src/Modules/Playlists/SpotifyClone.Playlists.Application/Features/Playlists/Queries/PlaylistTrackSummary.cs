namespace SpotifyClone.Playlists.Application.Features.Playlists.Queries;

/// <param name="AddedById">Who added the song: the owner or a collaborator (a collaborator may remove only their own songs).</param>
public sealed record PlaylistTrackSummary(
    Guid Id,
    int Position,
    Guid AddedById,
    DateTimeOffset AddedAtUtc);
