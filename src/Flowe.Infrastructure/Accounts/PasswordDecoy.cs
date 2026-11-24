// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace Flowe.Infrastructure.Accounts;

/// <summary>
/// An account that belongs to nobody, with the hash of a random password. Signing in with an
/// unknown username checks the password against it, which takes as long as checking a real
/// account, so the response time doesn't reveal whether the name exists (ADR 0012).
/// </summary>
internal sealed class PasswordDecoy(IPasswordHasher<Account> hasher)
{
    private readonly Lazy<Account> _account = new(() =>
    {
        var placeholder = new Account { Id = Guid.Empty, PasswordHash = "" };
        placeholder.PasswordHash = hasher.HashPassword(placeholder, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        return placeholder;
    });

    public Account Account => _account.Value;
}
