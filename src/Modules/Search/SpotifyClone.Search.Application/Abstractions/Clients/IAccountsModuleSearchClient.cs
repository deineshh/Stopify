using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Accounts;

namespace SpotifyClone.Search.Application.Abstractions.Clients;

public interface IAccountsModuleSearchClient
{
    Task<Result<IReadOnlyList<UserSharedDto>>> GetAllUsersAsync(
        CancellationToken cancellationToken = default);
}
