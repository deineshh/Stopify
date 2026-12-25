using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries;

namespace SpotifyClone.Streaming.Application.Abstractions.Data;

/// <summary>Keeps the mixes made for a user until it's time for new ones, a day later.</summary>
public interface IUserMixStore
{
    /// <summary>Null when the user has none, or theirs are old.</summary>
    Task<IReadOnlyList<MixDetails>?> GetAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        UserId userId,
        IReadOnlyList<MixDetails> mixes,
        CancellationToken cancellationToken = default);
}
