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

    /// <summary>Regional settings (requirements §13.3); appearance belongs to each device.</summary>
    public UserPreferences Preferences { get; private set; } = UserPreferences.Default;

    /// <summary>The avatar, 256 pixels square, or none: the initials stand in (requirements §6.1).</summary>
    public Guid? AvatarFileId { get; private set; }

    /// <summary>The same avatar at 64 pixels, for small places such as lists of people.</summary>
    public Guid? AvatarThumbnailFileId { get; private set; }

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
        UserPreferences preferences,
        DateTimeOffset now) =>
        new()
        {
            Id = id,
            Username = username,
            DisplayName = displayName,
            SystemRole = SystemRole.SuperAdmin,
            Status = UserStatus.Active,
            TimeZone = timeZone,
            Preferences = preferences,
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
        UserPreferences preferences,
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
            Preferences = preferences,
            CreatedAt = now,
        };
        inviteLink?.Use(user, now);
        user.Raise(new UserRegistered(id, inviteLink?.Id));
        return user;
    }

    /// <summary>The user changed the name everyone sees (requirements §6.1).</summary>
    public void ChangeDisplayName(DisplayName displayName) => DisplayName = displayName;

    /// <summary>The user chose other regional settings, which apply at once (requirements §13.3).</summary>
    public void ChangePreferences(UserPreferences preferences, TimeZoneId timeZone)
    {
        Preferences = preferences;
        TimeZone = timeZone;
    }

    /// <summary>
    /// A new avatar, in its two sizes. Returns the files of the avatar it replaces, which the caller
    /// deletes; a user has at most one avatar.
    /// </summary>
    public IReadOnlyList<Guid> SetAvatar(Guid fileId, Guid thumbnailFileId)
    {
        var replaced = AvatarFiles;
        AvatarFileId = fileId;
        AvatarThumbnailFileId = thumbnailFileId;
        return replaced;
    }

    /// <summary>Back to the initials. Returns the files of the removed avatar, which the caller deletes.</summary>
    public IReadOnlyList<Guid> RemoveAvatar()
    {
        var removed = AvatarFiles;
        AvatarFileId = null;
        AvatarThumbnailFileId = null;
        return removed;
    }

    private IReadOnlyList<Guid> AvatarFiles =>
        [.. new[] { AvatarFileId, AvatarThumbnailFileId }.OfType<Guid>()];
}
