// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Users;

/// <summary>
/// A user's app-wide role (requirements §6.7). The values are the ranks: Super Admin outranks
/// System Admin, which outranks User. Audit entries record them (ADR 0027).
/// </summary>
public enum SystemRole
{
    User = 1,
    SystemAdmin = 2,
    SuperAdmin = 3,
}
