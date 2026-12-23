using System.Reflection;
using FluentAssertions;
using NetArchTest.Rules;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Arch.Tests.Domain;

public sealed class ValueObjectTests
{
    private readonly Assembly _domainAssembly = typeof(SavedAlbumId).Assembly;

    [Fact]
    public void ValueObjects_Should_BeSealed()
    {
        // Arrange & Act
        TestResult result = Types.InAssembly(_domainAssembly)
            .That()
            .Inherit(typeof(ValueObject))
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .GetResult();

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }
}
