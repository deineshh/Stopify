using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Errors;
using SpotifyClone.Accounts.Domain.Aggregates.Users;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Commands.EditPrivacy;

internal sealed class EditUserPrivacyCommandHandler(
    IAccountsUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<EditUserPrivacyCommand, EditUserPrivacyCommandResult>
{
    private readonly IAccountsUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<EditUserPrivacyCommandResult>> Handle(
        EditUserPrivacyCommand request,
        CancellationToken cancellationToken)
    {
        // Not even admins: what somebody shows of themselves is their own decision.
        if (!_currentUser.IsAuthenticated || request.UserId != _currentUser.Id)
        {
            return Result.Failure<EditUserPrivacyCommandResult>(UserProfileErrors.NotOwned);
        }

        UserProfile? userProfile = await _unit.UserProfiles.GetByIdAsync(
            UserId.From(request.UserId),
            cancellationToken);
        if (userProfile is null)
        {
            return Result.Failure<EditUserPrivacyCommandResult>(UserProfileErrors.NotFound);
        }

        userProfile.EditPrivacy(request.SharesListeningActivity);

        return new EditUserPrivacyCommandResult();
    }
}
