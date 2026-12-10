// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Invites.CreateInviteLink;

/// <summary>
/// A new invite link. The token is shown this once: only its hash is stored, so the link can't be
/// shown again (requirements §14.3).
/// </summary>
public sealed record CreatedInviteLink(Guid Id, string Token, DateTimeOffset ExpiresAt)
{
    /// <summary>Keeps the token out of anything that prints the result.</summary>
    public override string ToString() => $"{nameof(CreatedInviteLink)} {{ {nameof(Id)} = {Id} }}";
}
