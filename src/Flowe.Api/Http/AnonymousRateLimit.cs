// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Threading.RateLimiting;
using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Flowe.Api.Http;

/// <summary>
/// The per-IP limit on the endpoints that need no sign-in, such as signing in and setup (ADR 0018).
/// Signed-in work is limited per user in the Application pipeline instead.
/// </summary>
internal static class AnonymousRateLimit
{
    public const string PolicyName = "anonymous";

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static void Configure(RateLimiterOptions options)
    {
        options.AddPolicy(PolicyName, http =>
        {
            var perMinute = http.RequestServices.GetRequiredService<IOptions<AnonymousRateLimitOptions>>().Value.PerMinute;
            return RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = Window, QueueLimit = 0 });
        });

        options.OnRejected = (context, cancellationToken) =>
        {
            var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : Window;
            return new ValueTask(ApiResults.Problem(Errors.RateLimited(retryAfter), context.HttpContext).ExecuteAsync(context.HttpContext));
        };
    }
}
