// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Security;

/// <summary>
/// Secrets from a cryptographically secure generator, and the hashes that are stored instead of
/// them (requirements §14.3).
/// </summary>
public interface ISecretGenerator
{
    /// <summary>256 random bits, URL-safe: session tokens and CSRF tokens.</summary>
    string CreateToken();

    /// <summary>A setup code such as <c>K7QD-M2XW-9FHR</c>: 60 random bits, easy to type.</summary>
    string CreateSetupCode();

    /// <summary>The hash that is stored and looked up in place of a secret.</summary>
    string Hash(string secret);
}
