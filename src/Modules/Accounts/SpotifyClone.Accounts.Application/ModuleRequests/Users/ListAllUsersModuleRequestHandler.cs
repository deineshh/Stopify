using SpotifyClone.Accounts.Application.Abstractions.Data;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Accounts;
using SpotifyClone.Shared.ModuleRequests.Accounts.Users;

namespace SpotifyClone.Accounts.Application.ModuleRequests.Users;

internal sealed class ListAllUsersModuleRequestHandler(
    IUserReadService userReadService)
    : IQueryHandler<ListAllUsersModuleRequest, IReadOnlyList<UserSharedDto>>
{
    private readonly IUserReadService _userReadService = userReadService;

    public async Task<Result<IReadOnlyList<UserSharedDto>>> Handle(
        ListAllUsersModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<UserSummary> users = await _userReadService.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<UserSharedDto>>([.. users
            .Select(u => new UserSharedDto(u.Id, u.DisplayName, u.Avatar?.ImageId))]);
    }
}
