// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Requests;

/// <summary>
/// The one handler of a command. Adapters inject this interface for the command they call; the
/// pipeline's decorators wrap the handler (ADR 0002).
/// </summary>
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
