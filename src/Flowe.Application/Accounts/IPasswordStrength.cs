// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts;

/// <summary>
/// Estimates how easy a password is to guess, so the password policy can refuse weak ones
/// (requirements §6.1). The estimate runs offline; nothing about the password leaves the server.
/// </summary>
public interface IPasswordStrength
{
    /// <summary>
    /// The lowest acceptable score, from 2 to 4 on zxcvbn's scale (ADR 0036). The web app gets it
    /// from the system status, so its strength meter uses the same threshold.
    /// </summary>
    int MinScore { get; }

    /// <summary>
    /// True when <paramref name="password"/> scores below <see cref="MinScore"/>.
    /// <paramref name="userInputs"/> are words tied to the account, such as its username and
    /// display name, which make a password weaker when it contains them.
    /// </summary>
    bool IsTooWeak(string password, IReadOnlyCollection<string> userInputs);
}
