// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>
/// Conflict detection for field edits (requirements §9.1, ADR 0007): an edit made on an older
/// version than the current one is refused, so nobody silently overwrites someone else's change.
/// </summary>
public static class Versions
{
    public static DomainError Conflict { get; } =
        new("concurrency.conflict", "Someone else changed this in the meantime.");
}
