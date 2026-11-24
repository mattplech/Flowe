// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>A request that only reads.</summary>
public interface IQuery<TResult> : IRequest<TResult>;
