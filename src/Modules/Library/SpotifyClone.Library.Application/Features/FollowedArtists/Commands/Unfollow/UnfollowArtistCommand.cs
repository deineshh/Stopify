using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Unfollow;

public sealed record UnfollowArtistCommand(
    Guid ArtistId)
    : ILibraryPersistentCommand<UnfollowArtistCommandResult>;
