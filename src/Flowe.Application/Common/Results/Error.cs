// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace Flowe.Application.Common.Results;

/// <summary>
/// An expected failure (ADR 0002). <see cref="Code"/> is stable, dotted and lower-case, and comes
/// from the catalog in <see cref="Errors"/>.
/// </summary>
[SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "Error is a keyword in Visual Basic only; Flowe is C#, and the architecture names the type.")]
public sealed record Error(string Code, string Message, ErrorKind Kind)
{
    /// <summary>Every invalid field, by its name in the request's JSON (requirements §5.5).</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<FieldError>>? FieldErrors { get; init; }

    /// <summary>How long to wait before trying again, for rate limits and a busy server.</summary>
    public TimeSpan? RetryAfter { get; init; }

    /// <summary>
    /// For a concurrency conflict: the entity as it is now, so the client can show the other change
    /// (architecture: REST API, Errors). For a name of an item in the trash: that item, so the
    /// client can offer to restore it.
    /// </summary>
    public object? Current { get; init; }
}
