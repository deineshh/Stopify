using MediatR;
using SpotifyClone.Search.Application.Abstractions.Services;
using SpotifyClone.Search.Application.Jobs;
using SpotifyClone.Search.Application.Models;
using SpotifyClone.Search.Application.Models.Documents;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Artists;

namespace SpotifyClone.Search.Application.EventHandlers.Artists;

internal sealed class ArtistUnbannedIntegrationEventHandler(
    ISearchIndexer searchIndexer,
    IBackgroundJobService backgroundJobs)
    : INotificationHandler<ArtistUnbannedIntegrationEvent>
{
    private readonly ISearchIndexer _searchIndexer = searchIndexer;
    private readonly IBackgroundJobService _backgroundJobs = backgroundJobs;

    public async Task Handle(
        ArtistUnbannedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var artist = new ArtistSearchDocument(
            notification.Id.ToString(),
            notification.Name,
            notification.IsVerified,
            notification.AvatarImageId.ToString());

        await _searchIndexer.IndexDocumentAsync(
            SearchIndexNames.Artists, artist, cancellationToken);

        // Banning removed the artist's albums and tracks too.
        _backgroundJobs.Enqueue<FullReindexJob>(job => job.ProcessAsync(CancellationToken.None));
    }
}
