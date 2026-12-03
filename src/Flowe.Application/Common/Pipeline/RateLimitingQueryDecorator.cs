// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>Queries count only against the limit their policy names, such as board loads.</summary>
internal sealed class RateLimitingQueryDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IActorContext actorContext,
    PolicyRegistry policies,
    IRateLimiter rateLimiter) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        var policy = policies.For(typeof(TQuery));
        return RequestRateLimits.Check(rateLimiter, actorContext.Actor, policy.RateLimits) is { } error
            ? error
            : await inner.HandleAsync(query, cancellationToken);
    }
}
