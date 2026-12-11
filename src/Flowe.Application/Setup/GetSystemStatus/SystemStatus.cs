// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Registration;

namespace Flowe.Application.Setup.GetSystemStatus;

/// <param name="SetupRequired">True until the first Super Admin exists; the web app then shows only the setup page.</param>
/// <param name="SourceCodeUrl">The source code of the running version, linked from every page (requirements §13.2).</param>
/// <param name="PasswordMinStrength">
/// The lowest zxcvbn score, from 2 to 4, that a new password needs (requirements §6.1), so the
/// web app's strength meter uses the server's threshold (ADR 0036).
/// </param>
/// <param name="Version">The running version, shown in the footer of every page (requirements §13.2).</param>
/// <param name="ChangelogUrl">The footer's "What's new" link: the changelog in the linked source.</param>
/// <param name="DocumentationUrl">The footer's "Documentation" link: the documentation in the linked source.</param>
/// <param name="Registration">
/// Whether anyone may create an account, so the sign-in page offers "Create account" only then
/// (requirements §6.3).
/// </param>
/// <param name="Demo">
/// Whether demo mode is on, so the sign-in page can say where the demo accounts are listed
/// (requirements §4.6). The accounts themselves are never sent.
/// </param>
public sealed record SystemStatus(
    bool SetupRequired,
    Uri SourceCodeUrl,
    int PasswordMinStrength,
    string Version,
    Uri ChangelogUrl,
    Uri DocumentationUrl,
    RegistrationMode Registration,
    bool Demo);
