// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>
/// Opens the unit of work for a command. Nothing is retried: row locks keep concurrent commands
/// from interfering, and a lock that isn't granted in time becomes <c>server.busy</c> (ADR 0007).
/// A unique constraint that refuses the commit gives the error its friendly check would have given.
/// </summary>
internal sealed class TransactionDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IUnitOfWork unitOfWork) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        await using var scope = unitOfWork.Open();
        try
        {
            return await inner.HandleAsync(command, cancellationToken);
        }
        catch (ServerBusyException exception)
        {
            return Errors.Busy(exception.RetryAfter);
        }
        catch (UniqueConstraintViolationException exception)
        {
            // A concurrent request won a race that the use case's own check couldn't see coming.
            return Errors.WithCode(exception.ErrorCode);
        }
    }
}
