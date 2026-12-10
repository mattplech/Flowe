// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Invites;

namespace Flowe.Application.Invites;

/// <summary>Invite links for commands (requirements §6.3).</summary>
public interface IInviteLinkRepository
{
    void Add(InviteLink link);

    /// <summary>
    /// The link a token belongs to, locked until the transaction ends, so two registrations can't
    /// both use it and a revocation can't delete it meanwhile.
    /// </summary>
    Task<InviteLink?> GetForUseAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>A link by its ID, locked like <see cref="GetForUseAsync"/>.</summary>
    Task<InviteLink?> GetForRevokeAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Revoking a link deletes it (requirements §6.3).</summary>
    void Remove(InviteLink link);

    /// <summary>Deletes the unused links that have expired, in one statement. Used links are kept for the admin area.</summary>
    Task<int> DeleteExpiredUnusedAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
