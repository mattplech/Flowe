// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Invites;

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
    /// The permissions of the user's system role (requirements §6.7). The 2FA requirement will
    /// leave them inactive until enrolment (step 8 of the delivery plan).
    /// </summary>
    public IReadOnlySet<SystemPermission> SystemPermissions => SystemRoles.PermissionsOf(SystemRole);

    public bool Has(SystemPermission permission) => SystemPermissions.Contains(permission);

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

    /// <summary>
    /// A user who created their own account on the registration page, with an invite link or
    /// while registration is open (requirements §6.3). New users have the User role. The caller has
    /// checked that the invite link, if any, is usable; this uses it up.
    /// </summary>
    public static User Register(
        Guid id,
        Username username,
        DisplayName displayName,
        TimeZoneId timeZone,
        InviteLink? inviteLink,
        DateTimeOffset now)
    {
        var user = new User
        {
            Id = id,
            Username = username,
            DisplayName = displayName,
            SystemRole = SystemRole.User,
            Status = UserStatus.Active,
            TimeZone = timeZone,
            CreatedAt = now,
        };
        inviteLink?.Use(user, now);
        user.Raise(new UserRegistered(id, inviteLink?.Id));
        return user;
    }
}
