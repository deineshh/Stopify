using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Ingestion.Application.Abstractions;

public interface IIngestionPersistentCommand
    : IPersistentCommand;

public interface IIngestionPersistentCommand<TResponse>
    : IPersistentCommand<TResponse>;
