// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Infrastructure.Requests;

/// <summary>
/// Runs each request in a scope of its own, with its actor set before anything else runs, as the
/// job scheduler does for jobs; the handler comes wrapped in the pipeline (ADR 0046).
/// </summary>
internal sealed class ScopedRequestRunner(IServiceScopeFactory scopeFactory) : IRequestRunner
{
    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, Actor? actor, CancellationToken cancellationToken)
        where TCommand : ICommand<TResult>
    {
        await using var scope = Open(actor);
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>()
            .HandleAsync(command, cancellationToken);
    }

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, Actor? actor, CancellationToken cancellationToken)
        where TQuery : IQuery<TResult>
    {
        await using var scope = Open(actor);
        return await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>()
            .HandleAsync(query, cancellationToken);
    }

    private AsyncServiceScope Open(Actor? actor)
    {
        var scope = scopeFactory.CreateAsyncScope();
        if (actor is not null)
        {
            scope.ServiceProvider.GetRequiredService<ActorContext>().Set(actor);
        }

        return scope;
    }
}
