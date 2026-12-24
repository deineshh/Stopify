using MediatR;
using SpotifyClone.Search.Application.Abstractions.Clients;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Accounts;
using SpotifyClone.Shared.ModuleRequests.Accounts.Users;

namespace SpotifyClone.Search.Infrastructure.Clients;

/// <summary>Sends module requests to Accounts in process.</summary>
internal sealed class AccountsModuleSearchClient(
    ISender sender)
    : IAccountsModuleSearchClient
{
    private readonly ISender _sender = sender;

    public Task<Result<IReadOnlyList<UserSharedDto>>> GetAllUsersAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllUsersModuleRequest(), cancellationToken);
}
