// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Domain.Invites;

namespace Flowe.Application.Invites.CreateInviteLink;

/// <summary>
/// Creates a single-use invite link (requirements §6.3). It needs ManageInvites and
/// re-authentication: with a stolen admin session, an invite link would give the attacker an
/// account of their own (requirements §6.4).
/// </summary>
/// <param name="ExpiresInDays">1, 3, 7, 14 or 30 days; 7 when left out.</param>
public sealed record CreateInviteLink(int ExpiresInDays = InviteLinkExpiry.DefaultDays)
    : ICommand<CreatedInviteLink>, ISystemRequest;
