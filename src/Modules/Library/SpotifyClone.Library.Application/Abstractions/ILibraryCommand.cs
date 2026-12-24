using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Library.Application.Abstractions;

public interface ILibraryPersistentCommand
    : IPersistentCommand;

public interface ILibraryPersistentCommand<TResponse>
    : IPersistentCommand<TResponse>;
