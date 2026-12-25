namespace SpotifyClone.Streaming.Application.Abstractions.Services.Models;

/// <param name="Name">What the device calls itself, e.g. "Chrome on Windows".</param>
/// <param name="Type">"computer", "smartphone" or "tablet".</param>
/// <param name="Volume">0–100, or null when it can't be changed from a player (iPhones).</param>
public sealed record ConnectedDevice(
    Guid Id,
    string Name,
    string Type,
    int? Volume = null);
