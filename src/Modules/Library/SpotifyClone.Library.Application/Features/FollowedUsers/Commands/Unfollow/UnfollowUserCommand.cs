using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;

public sealed record UnfollowUserCommand(
    Guid UserId)
    : ILibraryPersistentCommand<UnfollowUserCommandResult>;
