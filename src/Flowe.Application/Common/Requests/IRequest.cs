// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// An operation and what it returns. Every request is either an <see cref="ICommand{TResult}"/> or
/// an <see cref="IQuery{TResult}"/>, and declares exactly one authorization kind (ADR 0003).
/// </summary>
public interface IRequest<TResult>;
