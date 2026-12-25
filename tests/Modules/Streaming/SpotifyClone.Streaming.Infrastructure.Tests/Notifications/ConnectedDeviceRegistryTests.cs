using FluentAssertions;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Domain.ValueObjects;
using SpotifyClone.Streaming.Infrastructure.Notifications;

namespace SpotifyClone.Streaming.Infrastructure.Tests.Notifications;

public sealed class ConnectedDeviceRegistryTests
{
    private readonly UserId _userId = UserId.New();
    private readonly ConnectedDevice _computer = new(Guid.NewGuid(), "Chrome on Windows", "computer");
    private readonly ConnectedDevice _phone = new(Guid.NewGuid(), "Safari on iOS", "smartphone");

    private readonly ConnectedDeviceRegistry _registry = new();

    [Fact]
    public void GetAllByUserId_Should_ReturnEachDeviceOnce_When_ItHasSeveralConnections()
    {
        // Arrange
        _registry.Add(_userId, "tab-1", _computer);
        _registry.Add(_userId, "phone", _phone);
        _registry.Add(_userId, "tab-2", _computer);
        _registry.Add(UserId.New(), "other", new ConnectedDevice(Guid.NewGuid(), "Firefox on Linux", "computer"));

        // Act
        IReadOnlyList<ConnectedDevice> devices = _registry.GetAllByUserId(_userId);

        // Assert
        devices.Should().Equal(_computer, _phone);
    }

    [Fact]
    public void GetAllByUserId_Should_KeepDevice_When_OneOfItsConnectionsIsLeft()
    {
        // Arrange
        _registry.Add(_userId, "tab-1", _computer);
        _registry.Add(_userId, "tab-2", _computer);

        // Act
        _registry.Remove(_userId, "tab-2");

        // Assert
        _registry.GetAllByUserId(_userId).Should().Equal(_computer);
        _registry.FindConnectionId(_userId, DeviceId.From(_computer.Id)).Should().Be("tab-1");
    }

    [Fact]
    public void FindConnectionId_Should_ReturnNewestConnection()
    {
        // Arrange
        _registry.Add(_userId, "tab-1", _computer);
        _registry.Add(_userId, "tab-2", _computer);
        _registry.Add(_userId, "phone", _phone);

        // Act
        string? connectionId = _registry.FindConnectionId(_userId, DeviceId.From(_computer.Id));

        // Assert
        connectionId.Should().Be("tab-2");
    }

    [Fact]
    public void Remove_Should_ForgetDevice_When_ItWasItsLastConnection()
    {
        // Arrange
        _registry.Add(_userId, "tab-1", _computer);

        // Act
        _registry.Remove(_userId, "tab-1");
        _registry.Remove(_userId, "unknown");

        // Assert
        _registry.GetAllByUserId(_userId).Should().BeEmpty();
        _registry.FindConnectionId(_userId, DeviceId.From(_computer.Id)).Should().BeNull();
    }

    [Fact]
    public void SetVolume_Should_SayWhetherAnythingChanged()
    {
        // Arrange
        _registry.Add(_userId, "tab-1", _computer);
        _registry.Add(_userId, "tab-2", _computer);
        _registry.Add(_userId, "phone", _phone);

        // Act
        bool[] changed =
        [
            _registry.SetVolume(_userId, DeviceId.From(_computer.Id), 40),
            _registry.SetVolume(_userId, DeviceId.From(_computer.Id), 40),
            _registry.SetVolume(_userId, DeviceId.New(), 40),
        ];
        _registry.Remove(_userId, "tab-1");

        // Assert
        changed.Should().Equal(true, false, false);
        _registry.GetAllByUserId(_userId).Should().Equal(_computer with { Volume = 40 }, _phone);
    }

    [Fact]
    public void Registry_Should_LoseNothing_When_DevicesComeAndGoAtOnce()
    {
        // Act
        Parallel.For(0, 1000, i =>
        {
            _registry.Add(_userId, $"{i}", _phone);
            _registry.Remove(_userId, $"{i}");
            _registry.Add(_userId, $"stays-{i}", new ConnectedDevice(Guid.NewGuid(), $"{i}", "computer"));
        });

        // Assert
        _registry.GetAllByUserId(_userId).Should().HaveCount(1000).And.NotContain(_phone);
    }
}
