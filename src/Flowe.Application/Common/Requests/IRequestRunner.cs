// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Requests;

/// <summary>
/// Runs a request through the whole pipeline in a scope of its own, as an endpoint does, with the
/// given actor, or none for an anonymous request. Demo mode enters its sample data with it (ADR 0046).
/// </summary>
public interface IRequestRunner
{
    Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, Actor? actor, CancellationToken cancellationToken)
        where TCommand : ICommand<TResult>;

    Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, Actor? actor, CancellationToken cancellationToken)
        where TQuery : IQuery<TResult>;
}
