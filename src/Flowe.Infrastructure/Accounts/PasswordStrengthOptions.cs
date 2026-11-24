// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Accounts;

/// <summary>How strong a new password must be (requirements §6.1, ADR 0036).</summary>
public sealed class PasswordStrengthOptions
{
    /// <summary>
    /// The lowest acceptable zxcvbn score: 2 (about 10⁶ guesses), 3 (10⁸) or 4 (10¹⁰). Lower
    /// scores would make the check almost meaningless.
    /// </summary>
    [ConfigurationKeyName("FLOWE_PASSWORD_MIN_STRENGTH")]
    [Range(2, 4, ErrorMessage = "FLOWE_PASSWORD_MIN_STRENGTH must be 2, 3 or 4.")]
    public int MinScore { get; init; } = 3;
}
