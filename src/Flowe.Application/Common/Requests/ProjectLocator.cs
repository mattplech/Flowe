// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// A project as a request names it: by its internal ID or by its project key. A value that parses
/// as a UUID is an ID, anything else a key; the two can't be confused (architecture: Identifiers).
/// </summary>
public sealed record ProjectLocator
{
    private ProjectLocator(Guid? id, string? key)
    {
        Id = id;
        Key = key;
    }

    public Guid? Id { get; }

    /// <summary>The key as given, converted to uppercase like every project key (requirements §7.1).</summary>
    public string? Key { get; }

    public static ProjectLocator Parse(string value) =>
        Guid.TryParse(value, out var id) ? new ProjectLocator(id, null) : new ProjectLocator(null, value.Trim().ToUpperInvariant());

    public override string ToString() => Id?.ToString() ?? Key!;
}
