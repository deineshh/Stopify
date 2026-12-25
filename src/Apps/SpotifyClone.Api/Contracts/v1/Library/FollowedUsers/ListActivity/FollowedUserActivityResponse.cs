using SpotifyClone.Accounts.Application.Features.Accounts.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;

namespace SpotifyClone.Api.Contracts.v1.Library.FollowedUsers.ListActivity;

/// <summary>A User the current User follows, and the Track they play right now or have played last.</summary>
public sealed record FollowedUserActivityResponse(
    UserSummary User,
    TrackSummary Track,
    DateTimeOffset PlayedAtUtc,
    bool IsPlaying);
