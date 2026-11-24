// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// Every handler declares its policy. Handlers are internal, so the policy may use Domain's
/// permission catalogs without exposing them to presentation code (ADR 0003).
/// </summary>
public interface IHasPolicy
{
    static abstract OperationPolicy Policy { get; }
}
