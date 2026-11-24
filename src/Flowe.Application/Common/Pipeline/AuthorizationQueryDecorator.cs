// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Setup;

namespace Flowe.Application.Common.Pipeline;

internal sealed class AuthorizationQueryDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    PolicyRegistry policies,
    IActorContext actorContext,
    SetupMode setupMode) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken) =>
        RequestAuthorization.Check(typeof(TQuery), policies, actorContext, setupMode) is { } error
            ? error
            : await inner.HandleAsync(query, cancellationToken);
}
