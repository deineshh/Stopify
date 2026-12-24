using Moq;
using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Abstractions.Repositories;
using SpotifyClone.Accounts.Application.Abstractions.Services;
using SpotifyClone.Accounts.Application.Features.Auth.Commands.Logout;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Accounts.Application.Tests.Features.Auth.Commands.Logout;

public sealed class LogoutCommandHandlerTests
{
    private readonly Mock<IAccountsUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ITokenHasher> _tokenHasherMock;
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock;

    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _unitOfWorkMock = new Mock<IAccountsUnitOfWork>();
        _tokenHasherMock = new Mock<ITokenHasher>();
        _refreshTokenRepoMock = new Mock<IRefreshTokenRepository>();

        _unitOfWorkMock
            .Setup(u => u.RefreshTokens)
            .Returns(_refreshTokenRepoMock.Object);

        _handler = new LogoutCommandHandler(
            _unitOfWorkMock.Object,
            _tokenHasherMock.Object);
    }

    [Fact]
    public async Task Handle_Should_RevokeOnlyThisDevicesRefreshToken()
    {
        // Arrange
        _tokenHasherMock
            .Setup(h => h.Hash("rawRefreshToken"))
            .Returns("hashedRefreshToken");

        _refreshTokenRepoMock
            .Setup(r => r.RevokeAsync(
                "hashedRefreshToken",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        Result result = await _handler.Handle(new LogoutCommand("rawRefreshToken"), CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        _refreshTokenRepoMock.Verify(
            r => r.RevokeAsync(
                "hashedRefreshToken",
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
        _refreshTokenRepoMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_When_DeviceHasNoRefreshToken()
    {
        // Act
        Result result = await _handler.Handle(new LogoutCommand(null), CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        _refreshTokenRepoMock.VerifyNoOtherCalls();
    }
}
