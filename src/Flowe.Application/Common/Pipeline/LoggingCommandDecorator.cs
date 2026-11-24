// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Microsoft.Extensions.Logging;

namespace Flowe.Application.Common.Pipeline;

internal sealed class LoggingCommandDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    ILoggerFactory loggerFactory,
    TimeProvider timeProvider) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly ILogger _logger = RequestLog.CreateLogger(loggerFactory);

    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        var result = await inner.HandleAsync(command, cancellationToken);
        RequestLog.Completed(_logger, typeof(TCommand), result, timeProvider.GetElapsedTime(started));
        return result;
    }
}
