// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Users;

/// <summary>Requirements §6.1 and §6.9. Only active users can sign in.</summary>
public enum UserStatus
{
    Active,
    Deactivated,
    Deleted,
}
