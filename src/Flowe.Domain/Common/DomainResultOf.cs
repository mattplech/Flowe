// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>The outcome of a domain operation that produces a value: the value, or the rule it would have broken.</summary>
public sealed class DomainResult<T>
    where T : class
{
    private DomainResult(T? value, DomainError? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>The value, when the operation succeeded.</summary>
    public T? Value { get; }

    public DomainError? Error { get; }

    public static implicit operator DomainResult<T>(T value) => new(value, null);

    public static implicit operator DomainResult<T>(DomainError error) => new(null, error);
}
