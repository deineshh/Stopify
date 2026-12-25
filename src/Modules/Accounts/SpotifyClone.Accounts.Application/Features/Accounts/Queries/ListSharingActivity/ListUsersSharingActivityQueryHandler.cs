using SpotifyClone.Accounts.Application.Abstractions.Data;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Queries.ListSharingActivity;

internal sealed class ListUsersSharingActivityQueryHandler(
    IUserReadService userReadService)
    : IQueryHandler<ListUsersSharingActivityQuery, UsersSharingActivity>
{
    private readonly IUserReadService _userReadService = userReadService;

    public async Task<Result<UsersSharingActivity>> Handle(
        ListUsersSharingActivityQuery request,
        CancellationToken cancellationToken)
    {
        if (request.UserIds.Count == 0)
        {
            return new UsersSharingActivity([]);
        }

        IReadOnlyList<UserSummary> users = await _userReadService.ListSharingActivityAsync(
            request.UserIds, cancellationToken);

        return new UsersSharingActivity(users);
    }
}
