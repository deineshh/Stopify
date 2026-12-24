using Microsoft.Extensions.Logging;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Shared.BuildingBlocks.Application.Behaviors;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Library.Application.Behaviors;

public sealed class LibraryTransactionalPipelineBehavior<TRequest, TResponse>(
    ILibraryUnitOfWork unit,
    ILogger<LibraryTransactionalPipelineBehavior<TRequest, TResponse>> logger)
    : TransactionalPipelineBehaviorBase<TRequest, TResponse>(
        unit, typeof(ILibraryPersistentCommand), typeof(ILibraryPersistentCommand<>), logger)
    where TRequest : notnull
    where TResponse : IResult;
