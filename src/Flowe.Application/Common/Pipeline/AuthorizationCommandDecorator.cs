// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>Before validation, so a caller who may not run an operation learns nothing about its fields.</summary>
internal sealed class AuthorizationCommandDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    RequestAuthorization authorization) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken) =>
        await authorization.CheckAsync(command, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(command, cancellationToken);
}
