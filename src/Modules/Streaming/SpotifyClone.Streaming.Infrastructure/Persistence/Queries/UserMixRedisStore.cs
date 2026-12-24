using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries;

namespace SpotifyClone.Streaming.Infrastructure.Persistence.Queries;

internal sealed class UserMixRedisStore(
    IDistributedCache cache)
    : IUserMixStore
{
    private const string KeyPrefix = "user_mixes:";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IDistributedCache _cache = cache;
    private readonly DistributedCacheEntryOptions _options = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
    };

    public async Task<IReadOnlyList<MixDetails>?> GetAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        string? json = await _cache.GetStringAsync(GetKey(userId), cancellationToken);

        return string.IsNullOrEmpty(json)
            ? null
            : JsonSerializer.Deserialize<List<MixDetails>>(json, _jsonOptions);
    }

    public async Task SaveAsync(
        UserId userId,
        IReadOnlyList<MixDetails> mixes,
        CancellationToken cancellationToken = default)
        => await _cache.SetStringAsync(
            GetKey(userId),
            JsonSerializer.Serialize(mixes, _jsonOptions),
            _options,
            cancellationToken);

    private static string GetKey(UserId userId) => $"{KeyPrefix}{userId.Value}";
}
