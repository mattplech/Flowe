// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Invites;

/// <summary>A user with ManageInvites created an invite link (audited per requirements §6.7).</summary>
public sealed record InviteLinkCreated(Guid InviteLinkId, Guid CreatedByUserId, DateTimeOffset ExpiresAt) : IDomainEvent;

/// <summary>An unused invite link was revoked, which deletes it (requirements §6.3).</summary>
public sealed record InviteLinkRevoked(Guid InviteLinkId, Guid CreatedByUserId) : IDomainEvent;
