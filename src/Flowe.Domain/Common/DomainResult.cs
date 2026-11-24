// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>The outcome of a domain operation: success, or the rule it would have broken.</summary>
public sealed class DomainResult
{
    private DomainResult(DomainError? error) => Error = error;

    public static DomainResult Success { get; } = new(null);

    public DomainError? Error { get; }

    public bool IsSuccess => Error is null;

    public static DomainResult Failure(DomainError error) => new(error);

    public static implicit operator DomainResult(DomainError error) => Failure(error);
}
