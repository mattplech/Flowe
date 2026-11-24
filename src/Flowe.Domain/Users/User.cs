// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Users;

/// <summary>
/// A person's account. The password lives in Infrastructure's Identity account, which shares this
/// ID (ADR 0012); the username is unique together with old usernames, through the database.
/// </summary>
public sealed class User : AggregateRoot
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private User()
    {
    }

    public Guid Id { get; private set; }

    public Username Username { get; private set; } = null!;

    public DisplayName DisplayName { get; private set; } = null!;

    public SystemRole SystemRole { get; private set; }

    public UserStatus Status { get; private set; }

    public TimeZoneId TimeZone { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public int Rank => SystemRoles.RankOf(SystemRole);

    public bool CanSignIn => Status == UserStatus.Active;

    /// <summary>
    /// The first user, created by setup (requirements §6.2). Only setup creates it, through
    /// <see cref="Settings.SystemSettings.CompleteSetup"/>, which makes sure it happens once.
    /// </summary>
    public static User CreateFirstSuperAdmin(
        Guid id,
        Username username,
        DisplayName displayName,
        TimeZoneId timeZone,
        DateTimeOffset now) =>
        new()
        {
            Id = id,
            Username = username,
            DisplayName = displayName,
            SystemRole = SystemRole.SuperAdmin,
            Status = UserStatus.Active,
            TimeZone = timeZone,
            CreatedAt = now,
        };
}
