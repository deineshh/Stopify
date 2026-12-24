using Microsoft.EntityFrameworkCore;
using SpotifyClone.Playlists.Application.Abstractions.Repositories;
using SpotifyClone.Playlists.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;

namespace SpotifyClone.Playlists.Infrastructure.Persistence.Repositories;

internal sealed class OutboxEfCoreRepository(
    PlaylistsAppDbContext context)
    : IOutboxRepository
{
    private readonly PlaylistsAppDbContext _context = context;

    public async Task AddAsync(
        OutboxMessage outboxMessage,
        CancellationToken cancellationToken = default)
        => await _context.AddAsync(outboxMessage, cancellationToken);

    public async Task<IEnumerable<OutboxMessage>> GetPendings(
        CancellationToken cancellationToken = default)
        => await _context.OutboxMessages
            .Where(m => m.ProcessedOn == null && (m.Error == null || m.RetryOn <= DateTimeOffset.UtcNow))
            .OrderBy(m => m.OccurredOn)
            .Take(20)
            .ToListAsync(cancellationToken);
}
