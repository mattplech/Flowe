// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Infrastructure.Accounts;

/// <summary>
/// The Identity side of a user: it shares the user's ID and keeps what only authentication needs
/// (ADR 0012). Identity's password hasher works on it. The 2FA fields join it with step 8 of the
/// delivery plan.
/// </summary>
internal sealed class Account
{
    public required Guid Id { get; init; }

    public required string PasswordHash { get; set; }
}
