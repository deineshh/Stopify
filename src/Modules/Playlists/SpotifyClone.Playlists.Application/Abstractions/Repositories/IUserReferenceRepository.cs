namespace SpotifyClone.Playlists.Application.Abstractions.Repositories;

public interface IUserReferenceRepository
{
    Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task AddAsync(
        Guid userId,
        string name,
        Guid? avatarImageId,
        CancellationToken cancellationToken = default);

    Task RenameAsync(
        Guid userId,
        string name,
        CancellationToken cancellationToken = default);

    /// <param name="userId">The user.</param>
    /// <param name="avatarImageId">Null when they removed their photo.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    Task ChangeAvatarAsync(
        Guid userId,
        Guid? avatarImageId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
