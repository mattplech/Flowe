// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Users;

/// <summary>
/// Someone created an account on the registration page (requirements §6.3), audited with the
/// invite link they used, if any (requirements §10.2).
/// </summary>
public sealed record UserRegistered(Guid UserId, Guid? InviteLinkId) : IDomainEvent;
