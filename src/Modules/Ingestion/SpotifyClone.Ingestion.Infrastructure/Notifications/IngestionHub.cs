using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SpotifyClone.Ingestion.Infrastructure.Notifications;

/// <summary>Live import progress. Messages go to the signed-in user (Clients.User), on every device they have open.</summary>
[Authorize]
public sealed class IngestionHub : Hub
{
}
