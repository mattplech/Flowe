// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Infrastructure.Persistence.Locking;

/// <summary>
/// The fixed lock order that prevents deadlocks (ADR 0007): a command may skip levels, but never
/// goes back up. Several rows of one level are locked in ID order, in one query. Invite links come
/// right after their creator, whom deactivation and role changes will lock before revoking them.
/// </summary>
public enum LockLevel
{
    User = 1,
    InviteLink,
    Project,
    TaskCounter,
    Column,
    Tag,
    Task,
}
