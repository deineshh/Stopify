using Moq;
using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Errors;
using SpotifyClone.Accounts.Application.Features.Accounts.Commands.EditPrivacy;
using SpotifyClone.Accounts.Domain.Aggregates.Users;
using SpotifyClone.Accounts.Domain.Aggregates.Users.Enums;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Accounts.Application.Tests.Features.Accounts.Commands.EditPrivacy;

public sealed class EditUserPrivacyCommandHandlerTests
{
    private readonly UserProfile _user = UserProfile.Create(UserId.New(), "John Doe", null, Gender.Male);

    private readonly Mock<IAccountsUnitOfWork> _unitMock = new();
    private readonly Mock<IUserProfileRepository> _userProfilesMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private readonly EditUserPrivacyCommandHandler _handler;

    public EditUserPrivacyCommandHandlerTests()
    {
        _unitMock.SetupGet(u => u.UserProfiles).Returns(_userProfilesMock.Object);
        _userProfilesMock
            .Setup(r => r.GetByIdAsync(_user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_user);
        _currentUserMock.SetupGet(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.SetupGet(u => u.Id).Returns(_user.Id.Value);

        _handler = new EditUserPrivacyCommandHandler(_unitMock.Object, _currentUserMock.Object);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_Should_ChangeWhatUserShares(bool sharesListeningActivity)
    {
        // Arrange
        _user.EditPrivacy(!sharesListeningActivity);

        // Act
        Result<EditUserPrivacyCommandResult> result = await _handler.Handle(
            new EditUserPrivacyCommand(_user.Id.Value, sharesListeningActivity), CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(sharesListeningActivity, _user.SharesListeningActivity);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_ItIsSomebodyElse_EvenForAdmins()
    {
        // Arrange
        _currentUserMock.SetupGet(u => u.Id).Returns(Guid.NewGuid());
        _currentUserMock.Setup(u => u.IsInRole(UserRoles.Admin)).Returns(true);

        // Act
        Result<EditUserPrivacyCommandResult> result = await _handler.Handle(
            new EditUserPrivacyCommand(_user.Id.Value, true), CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains(UserProfileErrors.NotOwned, result.Errors);
        Assert.False(_user.SharesListeningActivity);
    }
}
