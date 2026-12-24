using FluentAssertions;
using Moq;
using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Abstractions.Repositories;
using SpotifyClone.Accounts.Application.Abstractions.Services;
using SpotifyClone.Accounts.Application.Features.Auth.Commands.ResetPassword.Confirm;
using SpotifyClone.Accounts.Application.Models;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Accounts.Application.Tests.Features.Auth.Commands.ConfirmPasswordReset;

public sealed class ConfirmUserPasswordResetCommandHandlerTests
{
    private readonly ConfirmUserPasswordResetCommand _command = new("test@test.com", "123456", "NewPassword123!");
    private readonly UserId _userId = UserId.New();

    private readonly Mock<IAccountsUnitOfWork> _unitMock = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock = new();
    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<IAccountVerificationService> _verificationServiceMock = new();

    private readonly ConfirmUserPasswordResetCommandHandler _handler;

    public ConfirmUserPasswordResetCommandHandlerTests()
    {
        _handler = new ConfirmUserPasswordResetCommandHandler(
            _unitMock.Object, _identityMock.Object, _verificationServiceMock.Object);

        _unitMock.Setup(x => x.RefreshTokens).Returns(_refreshTokenRepoMock.Object);
        _identityMock
            .Setup(x => x.FindByEmailAsync(_command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdentityUserInfo(_userId, _command.Email, null, true, false, false));
        _refreshTokenRepoMock
            .Setup(x => x.RevokeAllAsync(_userId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
    }

    [Fact]
    public async Task Handle_Should_LogOutEverywhere_When_PasswordWasReset()
    {
        // Arrange
        _verificationServiceMock
            .Setup(x => x.ConfirmPasswordResetAsync(
                _command.Email, _command.Code, _command.NewPassword, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        Result<ConfirmUserPasswordResetCommandResult> result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _refreshTokenRepoMock.Verify(
            x => x.RevokeAllAsync(_userId, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_LogNobodyOut_When_CodeIsWrong()
    {
        // Arrange
        _verificationServiceMock
            .Setup(x => x.ConfirmPasswordResetAsync(
                _command.Email, _command.Code, _command.NewPassword, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure());

        // Act
        Result<ConfirmUserPasswordResetCommandResult> result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        _refreshTokenRepoMock.VerifyNoOtherCalls();
    }
}
