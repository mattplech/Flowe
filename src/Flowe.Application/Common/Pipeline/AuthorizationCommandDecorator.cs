// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Setup;

namespace Flowe.Application.Common.Pipeline;

/// <summary>Before validation, so a caller who may not run an operation learns nothing about its fields.</summary>
internal sealed class AuthorizationCommandDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    PolicyRegistry policies,
    IActorContext actorContext,
    SetupMode setupMode) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken) =>
        RequestAuthorization.Check(typeof(TCommand), policies, actorContext, setupMode) is { } error
            ? error
            : await inner.HandleAsync(command, cancellationToken);
}
