using MediatR;
using SpotifyClone.Ingestion.Application.Jobs;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Events;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;

namespace SpotifyClone.Ingestion.Application.EventHandlers.ImportBatches;

internal sealed class ImportBatchWorkRequestedDomainEventHandler(
    IBackgroundJobService jobService)
    : INotificationHandler<ImportBatchWorkRequestedDomainEvent>
{
    private readonly IBackgroundJobService _jobService = jobService;

    public Task Handle(
        ImportBatchWorkRequestedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        Guid batchId = notification.Id.Value;

        _jobService.Enqueue<ImportBatchJob>(
            BackgroundJobQueues.Ingestion,
            job => job.RunAsync(batchId, CancellationToken.None));

        return Task.CompletedTask;
    }
}
