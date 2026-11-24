// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts.GetCurrentSession;

/// <summary>
/// The signed-in user, and the CSRF token that every request that changes something sends back in
/// its X-CSRF-Token header (ADR 0010).
/// </summary>
public sealed record CurrentSession(CurrentUser User, string CsrfToken);
