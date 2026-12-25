using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Queries.ListSharingActivity;

/// <summary>The ones of these users who let others see what they listen to.</summary>
public sealed record ListUsersSharingActivityQuery(
    IReadOnlyCollection<Guid> UserIds)
    : IQuery<UsersSharingActivity>;
