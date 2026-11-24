// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// A username in use, keyed by its lower-case form, so a name is unique regardless of letter case.
/// Old usernames, kept as sign-in aliases for 30 days, will claim their names here too
/// (architecture: Accounts on ASP.NET Core Identity).
/// </summary>
internal sealed class UsernameClaim
{
    public required string Name { get; init; }

    public required Guid UserId { get; init; }

    public static UsernameClaim For(User user) => new() { Name = user.Username.Normalized, UserId = user.Id };
}
