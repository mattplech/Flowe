// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json.Serialization;

namespace Flowe.Application.Logs;

/// <summary>A changed field with its old and new value, as the activity log shows it.</summary>
public sealed record FieldChange(string Field, string? OldValue, string? NewValue)
{
    /// <summary>
    /// The user the old value names, for fields whose values are people, such as assignees: the
    /// value is their username at the time, and the ID lets the log show their current name.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? OldUserId { get; init; }

    /// <summary>The user the new value names, as <see cref="OldUserId"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? NewUserId { get; init; }

    /// <summary>True when the values are left out on purpose, as for descriptions.</summary>
    public bool ValuesOmitted { get; private init; }

    /// <summary>
    /// Descriptions are recorded as changed without their text: they can be long, and keeping
    /// every version would make the log large and keep deleted text around (requirements §10.1).
    /// </summary>
    public static FieldChange WithoutValues(string field) => new(field, null, null) { ValuesOmitted = true };
}
