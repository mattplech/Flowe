// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts;

/// <summary>
/// Passwords, kept by the Identity account that shares its ID with the user (ADR 0012). Hashing is
/// deliberately slow, so it runs under the work limiter and throws
/// <see cref="Common.Persistence.ServerBusyException"/> when too much of it is waiting.
/// </summary>
public interface IAccountCredentials
{
    /// <summary>Hashes a password for <see cref="AddAccount"/>, before any lock is taken.</summary>
    Task<string> HashPasswordAsync(string password, CancellationToken cancellationToken);

    void AddAccount(Guid userId, string passwordHash);

    /// <summary>
    /// Checks a password. For an unknown user, a password is hashed all the same, so the response
    /// time doesn't reveal whether an account exists (requirements §6.4).
    /// </summary>
    Task<bool> VerifyPasswordAsync(Guid? userId, string password, CancellationToken cancellationToken);
}
