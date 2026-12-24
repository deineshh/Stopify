using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Follow;

public sealed record FollowArtistCommand(
    Guid ArtistId)
    : ILibraryPersistentCommand<FollowArtistCommandResult>;
