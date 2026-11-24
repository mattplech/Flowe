// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Infrastructure.Persistence.Locking;

/// <summary>
/// The fixed lock order that prevents deadlocks (ADR 0007): a command may skip levels, but never
/// goes back up. Several rows of one level are locked in ID order, in one query.
/// </summary>
public enum LockLevel
{
    User = 1,
    Project,
    TaskCounter,
    Column,
    Tag,
    Task,
}
