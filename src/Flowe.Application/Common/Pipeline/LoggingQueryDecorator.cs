// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Microsoft.Extensions.Logging;

namespace Flowe.Application.Common.Pipeline;

internal sealed class LoggingQueryDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    ILoggerFactory loggerFactory,
    TimeProvider timeProvider) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    private readonly ILogger _logger = RequestLog.CreateLogger(loggerFactory);

    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        var result = await inner.HandleAsync(query, cancellationToken);
        RequestLog.Completed(_logger, typeof(TQuery), result, timeProvider.GetElapsedTime(started));
        return result;
    }
}
