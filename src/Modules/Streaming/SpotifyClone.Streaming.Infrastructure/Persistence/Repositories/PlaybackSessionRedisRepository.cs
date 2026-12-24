using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;
using SpotifyClone.Streaming.Infrastructure.Persistence.Models;

namespace SpotifyClone.Streaming.Infrastructure.Persistence.Repositories;

public sealed class PlaybackSessionRedisRepository
    : IPlaybackSessionRepository
{
    private const string SessionKeyPrefix = "playback_session:";
    private const string QueueKeyPrefix = "playback_queue:";

    private readonly JsonSerializerOptions _jsonOptions;
    private readonly IDistributedCache _cache;
    private readonly IPublisher _publisher;
    private readonly DistributedCacheEntryOptions _options = new()
    {
        SlidingExpiration = TimeSpan.FromHours(24)
    };

    public PlaybackSessionRedisRepository(IDistributedCache cache, IPublisher publisher)
    {
        _cache = cache;
        _publisher = publisher;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<PlaybackSession?> GetByUserIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        string sessionKey = GetSessionKey(userId.Value);
        string queueKey = GetQueueKey(userId.Value);

        // 1. Запускаємо обидва запити до Redis паралельно
        Task<string?> sessionTask = _cache.GetStringAsync(sessionKey, cancellationToken);
        Task<string?> queueTask = _cache.GetStringAsync(queueKey, cancellationToken);

        await Task.WhenAll(sessionTask, queueTask);

        string? sessionJson = sessionTask.Result;
        string? queueJson = queueTask.Result;
        if (string.IsNullOrEmpty(sessionJson))
        {
            return null;
        }

        // 2. Десеріалізуємо основу (SessionCore)
        PlaybackSessionSnapshot snapshot = JsonSerializer.Deserialize<PlaybackSessionSnapshot>(
            sessionJson, _jsonOptions)
            ?? throw new JsonException("Failed to deserialize JSON into a valid Session.");

        // 3. Десеріалізуємо чергу, якщо вона є
        if (!string.IsNullOrEmpty(queueJson))
        {
            PlaybackQueueData queueData = JsonSerializer.Deserialize<PlaybackQueueData>(queueJson, _jsonOptions)
                ?? throw new JsonException("Failed to deserialize JSON into a valid Queue.");

            snapshot = snapshot with
            {
                CurrentQueue = queueData.CurrentQueue,
                PreviousQueue = queueData.PreviousQueue,
                OriginalQueue = queueData.OriginalQueue,
                UserQueue = queueData.UserQueue ?? []
            };
        }
        else
        {
            // The queue key expired before the session key: restore an empty queue, not nulls.
            snapshot = snapshot with
            {
                CurrentQueue = [],
                PreviousQueue = [],
                OriginalQueue = [],
                UserQueue = []
            };
        }

        return PlaybackSession.FromSnapshot(snapshot);
    }

    /// <summary>
    /// Saves right away and publishes the session's events, which the unit of work does for the
    /// aggregates that are in the database.
    /// </summary>
    public async Task SaveAsync(
        PlaybackSession session,
        CancellationToken cancellationToken = default)
    {
        PlaybackSessionSnapshot sessionSnapshot = session.ToSnapshot();

        var sessionData = new PlaybackSessionData(
            sessionSnapshot.Id,
            sessionSnapshot.UserId,
            sessionSnapshot.TrackId,
            sessionSnapshot.DeviceId,
            sessionSnapshot.ContextType,
            sessionSnapshot.ContextExternalId,
            sessionSnapshot.CurrentPositionMs,
            sessionSnapshot.IsPlaying,
            sessionSnapshot.IsShuffled,
            sessionSnapshot.RepeatMode,
            sessionSnapshot.UpdatedAtUtc,
            sessionSnapshot.ListenedMs);
        string sessionJson = JsonSerializer.Serialize(sessionData, _jsonOptions);
        string sessionKey = GetSessionKey(sessionSnapshot.UserId);
        await _cache.SetStringAsync(sessionKey, sessionJson, _options, cancellationToken);

        var queueData = new PlaybackQueueData(
            sessionSnapshot.CurrentQueue,
            sessionSnapshot.PreviousQueue,
            sessionSnapshot.OriginalQueue,
            sessionSnapshot.UserQueue ?? []);
        string queueJson = JsonSerializer.Serialize(queueData, _jsonOptions);
        string queueKey = GetQueueKey(sessionSnapshot.UserId);
        await _cache.SetStringAsync(queueKey, queueJson, _options, cancellationToken);

        List<DomainEvent> domainEvents = [.. session.DomainEvents];
        session.ClearDomainEvents();
        foreach (DomainEvent domainEvent in domainEvents)
        {
            await _publisher.Publish(domainEvent, cancellationToken);
        }
    }

    public async Task DeleteSessionAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        string key = GetSessionKey(userId.Value);
        await _cache.RemoveAsync(key, cancellationToken);
    }

    public async Task DeleteQueueAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        string key = GetQueueKey(userId.Value);
        await _cache.RemoveAsync(key, cancellationToken);
    }

    private static string GetSessionKey(Guid userId) => $"{SessionKeyPrefix}{userId}";
    private static string GetQueueKey(Guid userId) => $"{QueueKeyPrefix}{userId}";
}
