using Moq;
using SpotifyClone.Accounts.Application.Abstractions.Services;
using SpotifyClone.Accounts.Application.Errors;
using SpotifyClone.Accounts.Application.Features.Accounts.Commands.ChangeRole;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Accounts.Application.Tests.Features.Accounts.Commands.ChangeRole;

public sealed class ChangeUserRoleCommandHandlerTests
{
    private readonly Guid _adminId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private readonly ChangeUserRoleCommandHandler _handler;

    public ChangeUserRoleCommandHandlerTests()
    {
        _currentUserMock.SetupGet(u => u.Id).Returns(_adminId);

        _handler = new ChangeUserRoleCommandHandler(
            _identityMock.Object,
            _currentUserMock.Object);
    }

    [Fact]
    public async Task Handle_Should_ChangeRole()
    {
        // Arrange
        _identityMock
            .Setup(i => i.ChangeUserRoleAsync(_userId, UserRoles.Creator))
            .ReturnsAsync(Result.Success());

        // Act
        Result<ChangeUserRoleCommandResult> result = await _handler.Handle(
            new ChangeUserRoleCommand(_userId, UserRoles.Creator), CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserDoesNotExist()
    {
        // Arrange
        _identityMock
            .Setup(i => i.ChangeUserRoleAsync(_userId, UserRoles.Creator))
            .ReturnsAsync(Result.Failure(IdentityUserErrors.NotFound));

        // Act
        Result<ChangeUserRoleCommandResult> result = await _handler.Handle(
            new ChangeUserRoleCommand(_userId, UserRoles.Creator), CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains(IdentityUserErrors.NotFound, result.Errors);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_AdminChangesOwnRole()
    {
        // Act
        Result<ChangeUserRoleCommandResult> result = await _handler.Handle(
            new ChangeUserRoleCommand(_adminId, UserRoles.Listener), CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains(IdentityUserErrors.CannotChangeOwnRole, result.Errors);
        _identityMock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(UserRoles.Listener, true)]
    [InlineData(UserRoles.Creator, true)]
    [InlineData(UserRoles.Admin, true)]
    [InlineData("moderator", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Validator_Should_OnlyAcceptKnownRoles(string? role, bool expected)
    {
        // Act
        bool isValid = new ChangeUserRoleCommandValidator()
            .Validate(new ChangeUserRoleCommand(_userId, role!))
            .IsValid;

        // Assert
        Assert.Equal(expected, isValid);
    }
}
