// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Registration.CheckInviteLink;

/// <summary>
/// Whether an invite link can still be used, asked when the registration page opens (architecture:
/// Setup, registration and reset links). It never consumes the link. The token travels in the body,
/// never in the address (ADR 0029).
/// </summary>
public sealed record CheckInviteLink(string Token) : IQuery<InviteLinkCheck>, IAnonymousRequest
{
    /// <summary>Keeps the token out of anything that prints the request.</summary>
    public override string ToString() => nameof(CheckInviteLink);
}

/// <param name="Usable">
/// False for a link that doesn't exist, was revoked, was used or has expired: the answer never
/// tells which (requirements §6.3).
/// </param>
public sealed record InviteLinkCheck(bool Usable);
