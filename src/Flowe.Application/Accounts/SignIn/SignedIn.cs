// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts.SignIn;

/// <summary>
/// A new session. The token goes into the session cookie and nowhere else; the database keeps
/// only its hash (ADR 0010).
/// </summary>
public sealed record SignedIn(string SessionToken, DateTimeOffset ExpiresAt);
