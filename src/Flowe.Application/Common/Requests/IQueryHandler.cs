// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Requests;

/// <summary>The one handler of a query (ADR 0002).</summary>
public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
