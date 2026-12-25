using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;

public sealed record FollowUserCommand(
    Guid UserId)
    : ILibraryPersistentCommand<FollowUserCommandResult>;
