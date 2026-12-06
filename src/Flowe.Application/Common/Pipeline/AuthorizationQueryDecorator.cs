// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>Before validation, so a caller who may not run an operation learns nothing about its fields.</summary>
internal sealed class AuthorizationQueryDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    RequestAuthorization authorization) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken) =>
        await authorization.CheckAsync(query, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(query, cancellationToken);
}
