// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Accounts.GetCurrentSession;

/// <summary>
/// The signed-in user, with their effective system permissions (requirements §6.7), so the web
/// app shows the admin area and its sections only to those who can use them (requirements §6.8),
/// their avatar, if any, and the appearance and regional settings the web app applies (requirements §13.3).
/// </summary>
public sealed record CurrentUser(
    Guid Id,
    string Username,
    string DisplayName,
    IReadOnlyList<SystemPermissionCode> SystemPermissions,
    Avatar? Avatar,
    Preferences Preferences);
