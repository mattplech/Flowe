// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A field of a partial update that may be left out (architecture: REST API, Partial updates): a
/// field that wasn't sent stays as it is, while <c>null</c> clears it. The API reads it with a JSON
/// converter of its own; a field missing from the body keeps the default, which has no value.
/// </summary>
public readonly record struct PatchValue<T>
{
    public PatchValue(T value)
    {
        Value = value;
        HasValue = true;
    }

    /// <summary>Whether the field was sent, possibly as <c>null</c>.</summary>
    public bool HasValue { get; }

    /// <summary>The value sent; the type's default when none was.</summary>
    public T Value { get; }
}
