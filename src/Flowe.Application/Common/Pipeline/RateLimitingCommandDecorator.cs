// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>Before authorization, so that failed probing counts too (architecture: The pipeline).</summary>
internal sealed class RateLimitingCommandDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IActorContext actorContext,
    PolicyRegistry policies,
    IRateLimiter rateLimiter) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var policy = policies.For(typeof(TCommand));
        return RequestRateLimits.Check(rateLimiter, actorContext.Actor, [RateLimitClass.Writes, .. policy.RateLimits]) is { } error
            ? error
            : await inner.HandleAsync(command, cancellationToken);
    }
}
