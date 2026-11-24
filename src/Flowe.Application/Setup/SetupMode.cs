// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Security.Cryptography;
using System.Text;
using Flowe.Application.Common.Security;

namespace Flowe.Application.Setup;

/// <summary>
/// Whether the app waits for its first setup, and the one-time setup code (requirements §6.2).
/// Each start in setup mode creates a new code; only its hash stays in memory. There is one app
/// instance, so memory is the right place (requirements §4.2).
/// </summary>
public sealed class SetupMode(ISecretGenerator secrets)
{
    private string? _codeHash;

    public bool IsActive => Volatile.Read(ref _codeHash) is not null;

    /// <summary>Enters setup mode with a new code, and returns the code so it can be logged.</summary>
    public string Enter()
    {
        var code = secrets.CreateSetupCode();
        Volatile.Write(ref _codeHash, secrets.Hash(Normalize(code)));
        return code;
    }

    internal bool Accepts(string code)
    {
        var expected = Volatile.Read(ref _codeHash);
        return expected is not null && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(secrets.Hash(Normalize(code))));
    }

    /// <summary>Setup mode can never return once setup has completed.</summary>
    internal void Leave() => Volatile.Write(ref _codeHash, null);

    /// <summary>People type codes in lower case, with spaces, or without the hyphens.</summary>
    private static string Normalize(string code) =>
        string.Concat(code.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant));
}
