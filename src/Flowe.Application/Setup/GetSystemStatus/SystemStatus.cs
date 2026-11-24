// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Setup.GetSystemStatus;

/// <param name="SetupRequired">True until the first Super Admin exists; the web app then shows only the setup page.</param>
/// <param name="SourceCodeUrl">The source code of the running version, linked from every page (requirements §13.2).</param>
/// <param name="PasswordMinStrength">
/// The lowest zxcvbn score, from 2 to 4, that a new password needs (requirements §6.1), so the
/// web app's strength meter uses the server's threshold (ADR 0036).
/// </param>
public sealed record SystemStatus(bool SetupRequired, Uri SourceCodeUrl, int PasswordMinStrength);
