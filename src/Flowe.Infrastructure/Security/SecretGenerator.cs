// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Flowe.Application.Common.Security;

namespace Flowe.Infrastructure.Security;

/// <summary>
/// Secrets from the operating system's cryptographic generator (requirements §14.3). The secrets
/// are 256 random bits, so a plain SHA-256 hash protects them; no salt or slow hash is needed.
/// </summary>
internal sealed class SecretGenerator : ISecretGenerator
{
    /// <summary>Crockford's Base32: no I, L, O or U, which are easy to mistake for other characters.</summary>
    private const string SetupCodeAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    private const int SetupCodeGroups = 3;
    private const int SetupCodeGroupLength = 4;

    public string CreateToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    /// <summary>12 characters of 5 bits each: 60 bits, shown as XXXX-XXXX-XXXX (architecture: Setup).</summary>
    public string CreateSetupCode()
    {
        var characters = RandomNumberGenerator.GetItems<char>(SetupCodeAlphabet, SetupCodeGroups * SetupCodeGroupLength);
        return string.Join('-', characters.Chunk(SetupCodeGroupLength).Select(group => new string(group)));
    }

    public string Hash(string secret) => Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}
