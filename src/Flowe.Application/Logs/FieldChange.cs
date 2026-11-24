// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>A changed field with its old and new value, as the activity log shows it.</summary>
public sealed record FieldChange(string Field, string? OldValue, string? NewValue)
{
    /// <summary>True when the values are left out on purpose, as for descriptions.</summary>
    public bool ValuesOmitted { get; private init; }

    /// <summary>
    /// Descriptions are recorded as changed without their text: they can be long, and keeping
    /// every version would make the log large and keep deleted text around (requirements §10.1).
    /// </summary>
    public static FieldChange WithoutValues(string field) => new(field, null, null) { ValuesOmitted = true };
}
