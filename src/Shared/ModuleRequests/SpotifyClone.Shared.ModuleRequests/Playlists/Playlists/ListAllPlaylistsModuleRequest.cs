using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.Kernel.Contracts.Playlists;

namespace SpotifyClone.Shared.ModuleRequests.Playlists.Playlists;

/// <summary>Every playlist, private ones too, whoever asks. Not for answering a request of a user.</summary>
public sealed record ListAllPlaylistsModuleRequest
    : IQuery<IReadOnlyList<PlaylistSharedDto>>;
