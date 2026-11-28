using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Shared.BuildingBlocks.Application.Behaviors;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Behaviors;

public sealed class IngestionTransactionalPipelineBehavior<TRequest, TResponse>(
    IIngestionUnitOfWork unit,
    ILogger<IngestionTransactionalPipelineBehavior<TRequest, TResponse>> logger)
    : TransactionalPipelineBehaviorBase<TRequest, TResponse>(
        unit, typeof(IIngestionPersistentCommand), typeof(IIngestionPersistentCommand<>), logger)
    where TRequest : notnull
    where TResponse : IResult;
