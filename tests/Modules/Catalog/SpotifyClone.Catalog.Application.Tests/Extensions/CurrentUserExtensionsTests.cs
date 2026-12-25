using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Extensions;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Artists;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Extensions;

public sealed class CurrentUserExtensionsTests
{
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly Artist _own;
    private readonly Artist _someoneElses = Artist.Create(ArtistId.New(), "Someone else's", UserId.New());

    public CurrentUserExtensionsTests()
    {
        _own = Artist.Create(ArtistId.New(), "Own", _userId);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);
    }

    [Fact]
    public void CanManage_Should_BeTrue_When_UserOwnsEveryMainArtist()
        => _currentUser.Object.CanManage([_own.Id], [_own]).Should().BeTrue();

    [Fact]
    public void CanManage_Should_BeFalse_When_SomeoneElseOwnsAMainArtist()
        => _currentUser.Object.CanManage([_own.Id, _someoneElses.Id], [_own, _someoneElses]).Should().BeFalse();

    [Fact]
    public void CanManage_Should_BeFalse_When_AMainArtistWasNotFound()
    {
        // Banned artists aren't found: nobody's name is left to compare with.
        _currentUser.Object.CanManage([_someoneElses.Id], []).Should().BeFalse();
        _currentUser.Object.CanManage([_own.Id, _someoneElses.Id], [_own]).Should().BeFalse();
    }

    [Fact]
    public void CanManage_Should_BeFalse_When_UserIsNotAuthenticated()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(false);

        // Act
        bool canManage = _currentUser.Object.CanManage([_own.Id], [_own]);

        // Assert
        canManage.Should().BeFalse();
    }

    [Fact]
    public void CanManage_Should_BeTrue_When_UserIsAdmin()
    {
        // Arrange
        _currentUser.Setup(x => x.IsInRole(UserRoles.Admin))
            .Returns(true);

        // Act
        bool canManage = _currentUser.Object.CanManage([_someoneElses.Id], []);

        // Assert
        canManage.Should().BeTrue();
    }

    [Fact]
    public void CanManage_Should_FollowTheSameRule_When_ArtistsWereReadForAQuery()
    {
        // Arrange
        ArtistSummary own = Summary(_userId.Value);

        // Assert
        _currentUser.Object.CanManage([own]).Should().BeTrue();
        _currentUser.Object.CanManage([own, Summary(Guid.NewGuid())]).Should().BeFalse();
        _currentUser.Object.CanManage([own, Summary(null)]).Should().BeFalse();
        _currentUser.Object.CanManage([own, Summary(_userId.Value, ArtistStatus.Banned)]).Should().BeFalse();

        _currentUser.Setup(x => x.IsInRole(UserRoles.Admin))
            .Returns(true);
        _currentUser.Object.CanManage([Summary(null)]).Should().BeTrue();
    }

    private static ArtistSummary Summary(Guid? ownerId, ArtistStatus? status = null)
        => new(Guid.NewGuid(), "Artist", (status ?? ArtistStatus.Verified).Value, ownerId, null);
}
