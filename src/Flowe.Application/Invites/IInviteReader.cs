// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Invites.ListInvites;

namespace Flowe.Application.Invites;

/// <summary>The read side of invite links: projections straight into DTOs (architecture: Persistence).</summary>
public interface IInviteReader
{
    /// <summary>Active links (unused and not expired), newest first, and used links, most recently used first.</summary>
    Task<InviteList> ListAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Whether a link with this token hash exists, is unused and hasn't expired.</summary>
    Task<bool> IsUsableAsync(string tokenHash, DateTimeOffset now, CancellationToken cancellationToken);
}
