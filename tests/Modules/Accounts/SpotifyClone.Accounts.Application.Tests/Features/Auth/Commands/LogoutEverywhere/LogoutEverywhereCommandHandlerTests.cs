using Moq;
using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Abstractions.Repositories;
using SpotifyClone.Accounts.Application.Errors;
using SpotifyClone.Accounts.Application.Features.Auth.Commands.LogoutEverywhere;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Accounts.Application.Tests.Features.Auth.Commands.LogoutEverywhere;

public sealed class LogoutEverywhereCommandHandlerTests
{
    private readonly UserId _userId = UserId.New();

    private readonly Mock<IAccountsUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();

    private readonly LogoutEverywhereCommandHandler _handler;

    public LogoutEverywhereCommandHandlerTests()
    {
        _unitOfWorkMock
            .Setup(u => u.RefreshTokens)
            .Returns(_refreshTokenRepoMock.Object);

        _handler = new LogoutEverywhereCommandHandler(
            _unitOfWorkMock.Object,
            _currentUserMock.Object);
    }

    [Fact]
    public async Task Handle_Should_RevokeAllRefreshTokensOfUser()
    {
        // Arrange
        _currentUserMock.SetupGet(u => u.IsAuthenticated).Returns(true);
        _currentUserMock.SetupGet(u => u.Id).Returns(_userId.Value);
        _refreshTokenRepoMock
            .Setup(r => r.RevokeAllAsync(_userId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        Result result = await _handler.Handle(new LogoutEverywhereCommand(), CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        _refreshTokenRepoMock.Verify(
            r => r.RevokeAllAsync(_userId, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NotLoggedIn()
    {
        // Act
        Result result = await _handler.Handle(new LogoutEverywhereCommand(), CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains(AuthErrors.NotLoggedIn, result.Errors);
        _refreshTokenRepoMock.VerifyNoOtherCalls();
    }
}
