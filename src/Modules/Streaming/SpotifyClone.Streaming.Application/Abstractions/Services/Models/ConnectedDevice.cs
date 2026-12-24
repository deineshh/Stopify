namespace SpotifyClone.Streaming.Application.Abstractions.Services.Models;

/// <param name="Name">What the device calls itself, e.g. "Chrome on Windows".</param>
/// <param name="Type">"computer", "smartphone" or "tablet".</param>
public sealed record ConnectedDevice(
    Guid Id,
    string Name,
    string Type);
