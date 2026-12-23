using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedArtists;

public interface IFollowedArtistRepository
{
    Task<FollowedArtist?> GetAsync(
        UserId userId,
        ArtistId artistId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<FollowedArtist>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        FollowedArtist followedArtist,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        FollowedArtist followedArtist,
        CancellationToken cancellationToken = default);

    Task DeleteAllAsync(
        IEnumerable<FollowedArtist> followedArtists,
        CancellationToken cancellationToken = default);
}
