// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Users;

namespace Flowe.Domain.Invites;

/// <summary>
/// A single-use link that lets one person register (requirements §6.3). The link carries a random
/// token; only its hash is stored. Used links are kept, so the admin area shows who used them;
/// revoking an unused link deletes it.
/// </summary>
public sealed class InviteLink : AggregateRoot
{
    public static DomainError AlreadyUsed { get; } =
        new("invite.already_used", "This invite link has already been used, so there is nothing to revoke.");

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private InviteLink()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>The hash of the token in the link, never the token itself.</summary>
    public string TokenHash { get; private set; } = "";

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? UsedAt { get; private set; }

    public Guid? UsedByUserId { get; private set; }

    public bool IsUsed => UsedAt is not null;

    /// <summary>Only a user with ManageInvites creates invite links (requirements §6.7).</summary>
    public static InviteLink Create(Guid id, User creator, string tokenHash, InviteLinkExpiry expiry, DateTimeOffset now)
    {
        if (!creator.Has(SystemPermission.ManageInvites))
        {
            throw new ArgumentException("Only users with ManageInvites create invite links.", nameof(creator));
        }

        var link = new InviteLink
        {
            Id = id,
            TokenHash = tokenHash,
            CreatedByUserId = creator.Id,
            CreatedAt = now,
            ExpiresAt = now + expiry.Duration,
        };
        link.Raise(new InviteLinkCreated(id, creator.Id, link.ExpiresAt));
        return link;
    }

    /// <summary>Unused and not expired. Revoked links don't exist any more.</summary>
    public bool IsUsableAt(DateTimeOffset now) => !IsUsed && now < ExpiresAt;

    /// <summary>Records the account the link created. Registration checks <see cref="IsUsableAt"/> first.</summary>
    public void Use(User newUser, DateTimeOffset now)
    {
        if (!IsUsableAt(now))
        {
            throw new InvalidOperationException("Only a usable invite link can be used.");
        }

        UsedAt = now;
        UsedByUserId = newUser.Id;
    }

    /// <summary>Unused links can be revoked; the caller then deletes the link (requirements §6.3).</summary>
    public DomainResult Revoke()
    {
        if (IsUsed)
        {
            return AlreadyUsed;
        }

        Raise(new InviteLinkRevoked(Id, CreatedByUserId));
        return DomainResult.Success;
    }
}
