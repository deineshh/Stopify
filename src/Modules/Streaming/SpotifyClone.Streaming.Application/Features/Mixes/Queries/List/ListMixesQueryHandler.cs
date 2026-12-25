using System.Security.Cryptography;
using System.Text;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;
using SpotifyClone.Streaming.Application.Abstractions.Clients;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries.List;

internal sealed class ListMixesQueryHandler(
    ICatalogModuleStreamingClient catalogClient,
    IPlaybackHistoryEntryReadService playbackHistoryEntryReadService,
    IUserMixStore userMixStore,
    ICurrentUser currentUser)
    : IQueryHandler<ListMixesQuery, MixList>
{
    private const int MaxDailyMixes = 6;
    private const int MinDailyMixLength = 10;
    private const int MaxDailyMixLength = 50;

    /// <summary>The other mixes, and how many songs a User has to play before they get any.</summary>
    private const int MinLength = 5;
    private const int MaxLength = 30;

    /// <summary>How often a song has to be played lately to be on repeat.</summary>
    private const int MinPlaysOnRepeat = 2;

    /// <summary>How many of the User's songs are looked at.</summary>
    private const int MaxPlayed = 1000;

    /// <summary>How many of them a daily mix can start from.</summary>
    private const int MaxSeeds = 30;

    /// <summary>The most similar songs to each of those that are looked at.</summary>
    private const int MaxSimilar = 300;

    /// <summary>What two songs with the same artist or genre have in common at least.</summary>
    private const int SameKind = 2;

    /// <summary>What counts as lately.</summary>
    private static readonly TimeSpan _recentPeriod = TimeSpan.FromDays(28);

    private readonly ICatalogModuleStreamingClient _catalogClient = catalogClient;
    private readonly IPlaybackHistoryEntryReadService _playbackHistoryEntryReadService = playbackHistoryEntryReadService;
    private readonly IUserMixStore _userMixStore = userMixStore;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<MixList>> Handle(
        ListMixesQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<MixList>(MixErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);

        IReadOnlyList<MixDetails>? savedMixes = await _userMixStore.GetAsync(userId, cancellationToken);
        if (savedMixes is not null)
        {
            return new MixList(savedMixes);
        }

        IReadOnlyList<TrackPlaysSummary> played = await _playbackHistoryEntryReadService.ListMostPlayedTracksByUserAsync(
            userId, DateTimeOffset.UtcNow - _recentPeriod, MaxPlayed, cancellationToken);
        if (played.Count < MinLength)
        {
            return new MixList([]);
        }

        List<Seed> seeds = await GetSeedsAsync(
            played, cancellationToken);
        Dictionary<TrackId, RadioCandidate> discoveries = await GetDiscoveriesAsync(
            played, seeds, cancellationToken);

        IReadOnlyList<MixDetails> mixes =
        [
            .. ComposeDailyMixes(userId, played, seeds, discoveries),
            .. ComposeOnRepeat(userId, played),
            .. ComposeDiscover(userId, discoveries),
        ];
        await _userMixStore.SaveAsync(userId, mixes, cancellationToken);

        return new MixList(mixes);
    }

    /// <summary>
    /// The songs the User plays the most, one of each kind, with what's similar to them. Ones that
    /// are gone from the catalog are left out.
    /// </summary>
    private async Task<List<Seed>> GetSeedsAsync(
        IReadOnlyList<TrackPlaysSummary> played,
        CancellationToken cancellationToken)
    {
        var seeds = new List<Seed>();
        var covered = new HashSet<Guid>();

        foreach (TrackPlaysSummary track in played.Take(MaxSeeds))
        {
            // Songs of a kind that has a seed already don't need to be looked up.
            if (covered.Contains(track.TrackId))
            {
                continue;
            }

            Result<IReadOnlyList<SimilarTrackModuleDto>> similarResult = await _catalogClient.FindSimilarTracksAsync(
                track.TrackId, MaxSimilar, cancellationToken);
            if (similarResult.IsFailure)
            {
                continue;
            }

            List<SimilarTrackModuleDto> similar = [.. similarResult.Value.Where(t => t.Score > 0)];
            seeds.Add(new Seed(TrackId.From(track.TrackId), similar));
            covered.UnionWith(similar.Where(t => t.Score >= SameKind).Select(t => t.TrackId));
        }

        return seeds;
    }

    /// <summary>Songs the User has never played that have something in common with the ones they do.</summary>
    private async Task<Dictionary<TrackId, RadioCandidate>> GetDiscoveriesAsync(
        IReadOnlyList<TrackPlaysSummary> played,
        List<Seed> seeds,
        CancellationToken cancellationToken)
    {
        var playedIds = played.Select(t => t.TrackId).ToHashSet();
        List<SimilarTrackModuleDto> unheard = [.. seeds
            .SelectMany(s => s.Similar)
            .Where(t => !playedIds.Contains(t.TrackId))
            .GroupBy(t => t.TrackId)
            .Select(g => g.MaxBy(t => t.Score)!)];
        if (unheard.Count == 0)
        {
            return [];
        }

        // All plays count here, so nothing is recent.
        IReadOnlyList<TrackPlaysSummary> plays = await _playbackHistoryEntryReadService.ListMostPlayedTracksAsync(
            [.. unheard.Select(t => TrackId.From(t.TrackId))],
            DateTimeOffset.UtcNow,
            unheard.Count,
            cancellationToken);
        var playsByTrack = plays.ToDictionary(t => t.TrackId, t => t.TotalPlays);

        return unheard
            .Select(t => ToCandidate(t, playsByTrack.GetValueOrDefault(t.TrackId)))
            .ToDictionary(c => c.TrackId);
    }

    /// <summary>
    /// One mix for each kind of music, no song in two of them. What the User plays that isn't in
    /// any (its kind has too few songs) makes up the last one.
    /// </summary>
    private static List<MixDetails> ComposeDailyMixes(
        UserId userId,
        IReadOnlyList<TrackPlaysSummary> played,
        List<Seed> seeds,
        Dictionary<TrackId, RadioCandidate> discoveries)
    {
        var left = played.ToDictionary(t => TrackId.From(t.TrackId), t => t.RecentPlays + t.TotalPlays);
        var leftDiscoveries = new Dictionary<TrackId, RadioCandidate>(discoveries);
        var mixes = new List<MixDetails>();

        foreach ((TrackId seedId, IReadOnlyList<SimilarTrackModuleDto> similar) in seeds)
        {
            if (mixes.Count == MaxDailyMixes || !left.TryGetValue(seedId, out int seedPlays))
            {
                continue;
            }

            List<SimilarTrackModuleDto> sameKind = [.. similar.Where(t => t.Score >= SameKind)];

            // What makes the mix is most like itself.
            List<RadioCandidate> favorites =
            [
                new RadioCandidate(seedId, Guid.Empty, sameKind.Count > 0 ? sameKind.Max(t => t.Score) : 0, seedPlays, IsJustHeard: false),
                .. sameKind
                    .Where(t => left.ContainsKey(TrackId.From(t.TrackId)))
                    .Select(t => ToCandidate(t, left[TrackId.From(t.TrackId)])),
            ];
            List<RadioCandidate> unheard = [.. sameKind
                .Where(t => leftDiscoveries.ContainsKey(TrackId.From(t.TrackId)))
                .Select(t => leftDiscoveries[TrackId.From(t.TrackId)] with { Similarity = t.Score })];

            if (favorites.Count + unheard.Count < MinDailyMixLength)
            {
                continue;
            }

            mixes.Add(CreateDailyMix(userId, mixes.Count + 1, favorites, unheard));
            favorites.ForEach(c => left.Remove(c.TrackId));
            unheard.ForEach(c => leftDiscoveries.Remove(c.TrackId));
        }

        if (mixes.Count < MaxDailyMixes && left.Count >= MinDailyMixLength)
        {
            mixes.Add(CreateDailyMix(
                userId,
                mixes.Count + 1,
                [.. left.Select(t => new RadioCandidate(t.Key, Guid.Empty, 0, t.Value, IsJustHeard: false))],
                []));
        }

        return mixes;
    }

    private static MixDetails CreateDailyMix(
        UserId userId,
        int number,
        List<RadioCandidate> favorites,
        List<RadioCandidate> unheard)
        => CreateMix(
            userId, MixType.Daily, number, MixComposer.Compose(favorites, unheard, MaxDailyMixLength, NextRandom));

    private static IEnumerable<MixDetails> ComposeOnRepeat(
        UserId userId,
        IReadOnlyList<TrackPlaysSummary> played)
    {
        List<TrackId> onRepeat = [.. played
            .Where(t => t.RecentPlays >= MinPlaysOnRepeat)
            .Take(MaxLength)
            .Select(t => TrackId.From(t.TrackId))];

        return onRepeat.Count < MinLength
            ? []
            : [CreateMix(userId, MixType.OnRepeat, 1, onRepeat)];
    }

    private static IEnumerable<MixDetails> ComposeDiscover(
        UserId userId,
        Dictionary<TrackId, RadioCandidate> discoveries)
        => discoveries.Count < MinLength
            ? []
            : [CreateMix(userId, MixType.Discover, 1, RadioMixer.Mix(discoveries.Values, MaxLength, NextRandom))];

    private static MixDetails CreateMix(
        UserId userId,
        MixType type,
        int number,
        IReadOnlyList<TrackId> trackIds)
        => new(
            new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId.Value}:{type}:{number}")).AsSpan(0, 16)),
            type,
            number,
            [.. trackIds.Select(id => id.Value)]);

    private static RadioCandidate ToCandidate(SimilarTrackModuleDto track, int plays)
        => new(
            TrackId.From(track.TrackId),
            track.MainArtistIds.Count > 0 ? track.MainArtistIds[0] : Guid.Empty,
            track.Score,
            plays,
            IsJustHeard: false);

    private static double NextRandom()
        => RandomNumberGenerator.GetInt32(int.MaxValue) / (double)int.MaxValue;

    /// <summary>A song the User plays, and what has something in common with it.</summary>
    private sealed record Seed(
        TrackId TrackId,
        IReadOnlyList<SimilarTrackModuleDto> Similar);
}
