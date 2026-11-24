// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Microsoft.Extensions.Options;

namespace Flowe.Infrastructure.Accounts;

/// <summary>
/// The password strength estimate of zxcvbn (ADR 0036): it recognises dictionary words, names,
/// common passwords, keyboard patterns, repeats, sequences, dates and l33t spellings, and
/// estimates how many guesses an attacker would need. Passwords scoring below
/// <see cref="PasswordStrengthOptions.MinScore"/> are refused. The words tied to the account are
/// passed one by one, because zxcvbn finds "Jana" in a password but not "Jana Nováková" as a
/// phrase; "Flowe" itself always counts as one of them.
/// </summary>
internal sealed class ZxcvbnPasswordStrength(IOptions<PasswordStrengthOptions> options) : IPasswordStrength
{
    private static readonly string[] ServiceWords = ["flowe"];

    public int MinScore { get; } = options.Value.MinScore;

    public bool IsTooWeak(string password, IReadOnlyCollection<string> userInputs)
    {
        var inputs = userInputs
            .SelectMany(input => input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Select(word => word.ToLowerInvariant())
            .Concat(ServiceWords)
            .Distinct();

        return Zxcvbn.Core.EvaluatePassword(password, inputs).Score < MinScore;
    }
}
