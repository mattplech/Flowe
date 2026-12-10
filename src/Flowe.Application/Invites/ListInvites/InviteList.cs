// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Invites.ListInvites;

/// <param name="Active">Unused links that haven't expired, newest first. Expired ones are left out; the cleanup job deletes them.</param>
/// <param name="Used">Links someone registered with, most recently used first.</param>
public sealed record InviteList(IReadOnlyList<ActiveInvite> Active, IReadOnlyList<UsedInvite> Used);

/// <summary>An invite link that can still be used, and so revoked.</summary>
public sealed record ActiveInvite(Guid Id, UserSummary CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

/// <summary>An invite link that created an account: who used it and when (requirements §6.3).</summary>
public sealed record UsedInvite(Guid Id, UserSummary UsedBy, DateTimeOffset UsedAt, UserSummary CreatedBy, DateTimeOffset CreatedAt);
