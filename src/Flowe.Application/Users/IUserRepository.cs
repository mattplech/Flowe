// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Application.Users;

/// <summary>Users for commands, and for the log writers in the same transaction.</summary>
public interface IUserRepository
{
    /// <summary>Adds a user, and claims its username so nobody else can have it, whatever the letter case.</summary>
    void Add(User user);

    /// <summary>Also finds a user added in this unit of work and not yet saved.</summary>
    Task<User?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the user's row until the transaction ends, for limits counted per user, such as the
    /// project limit: two requests at once can't both pass it (architecture: Limits).
    /// </summary>
    Task LockAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The account an entered sign-in name belongs to, regardless of letter case.</summary>
    Task<User?> FindBySignInNameAsync(string name, CancellationToken cancellationToken);
}
