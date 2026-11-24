// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using FluentValidation;

namespace Flowe.Application.Common.Pipeline;

internal sealed class ValidationQueryDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken) =>
        await RequestValidation.ValidateAsync(validators, query, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(query, cancellationToken);
}
