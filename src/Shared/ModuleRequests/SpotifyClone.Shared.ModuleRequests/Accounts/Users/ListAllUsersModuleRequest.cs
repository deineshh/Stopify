using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.Kernel.Contracts.Accounts;

namespace SpotifyClone.Shared.ModuleRequests.Accounts.Users;

/// <summary>Every user, whoever asks. Not for answering a request of a user.</summary>
public sealed record ListAllUsersModuleRequest
    : IQuery<IReadOnlyList<UserSharedDto>>;
