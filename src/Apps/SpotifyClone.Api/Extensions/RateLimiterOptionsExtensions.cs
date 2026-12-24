using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace SpotifyClone.Api.Extensions;

internal static class RateLimiterOptionsExtensions
{
    /// <summary>
    /// A fixed window for each client (by IP address), so one that keeps trying can't use up
    /// everybody else's attempts.
    /// </summary>
    public static RateLimiterOptions AddFixedWindowLimiterPerClient(
        this RateLimiterOptions options,
        string policyName,
        int permitLimit,
        TimeSpan window)
        => options.AddPolicy(policyName, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = 0,
            }));
}
