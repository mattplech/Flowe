// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>A user was invited to a project with the role they get by accepting (requirements §7.4).</summary>
public sealed record MemberInvited(Guid ProjectId, Guid InvitationId, Guid UserId, Guid RoleId) : IDomainEvent;

/// <summary>The role a pending invitation offers was changed.</summary>
public sealed record InvitationRoleChanged(Guid ProjectId, Guid InvitationId, Guid UserId, Guid OldRoleId, Guid NewRoleId) : IDomainEvent;

/// <summary>A pending invitation was revoked, which removes it.</summary>
public sealed record InvitationRevoked(Guid ProjectId, Guid InvitationId, Guid UserId) : IDomainEvent;

/// <summary>The invited user accepted and became a member with the offered role.</summary>
public sealed record InvitationAccepted(Guid ProjectId, Guid InvitationId, Guid UserId, Guid RoleId) : IDomainEvent;

/// <summary>The invited user declined, which removes the invitation; they can be invited again.</summary>
public sealed record InvitationDeclined(Guid ProjectId, Guid InvitationId, Guid UserId) : IDomainEvent;

/// <summary>
/// A member's role changed. When the new role can't be assigned to tasks and the old one could,
/// the use case removes the member's task assignments in the same transaction (requirements §7.4).
/// </summary>
public sealed record MemberRoleChanged(Guid ProjectId, Guid UserId, Guid OldRoleId, Guid NewRoleId) : IDomainEvent;

/// <summary>A member was removed by someone with ManageMembers; their task assignments go with the membership.</summary>
public sealed record MemberRemoved(Guid ProjectId, Guid UserId, Guid RoleId) : IDomainEvent;

/// <summary>A member left the project of their own accord; their task assignments go with the membership.</summary>
public sealed record MemberLeft(Guid ProjectId, Guid UserId) : IDomainEvent;
