// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>A request that changes something. Read-only credentials may never run one (requirements §6.11).</summary>
public interface ICommand<TResult> : IRequest<TResult>;
