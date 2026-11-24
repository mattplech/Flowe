// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using FluentValidation;

namespace Flowe.Application.Common.Pipeline;

internal sealed class ValidationCommandDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken) =>
        await RequestValidation.ValidateAsync(validators, command, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(command, cancellationToken);
}
