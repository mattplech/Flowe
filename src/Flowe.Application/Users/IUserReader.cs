// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;

namespace Flowe.Application.Users;

/// <summary>The read side of users: projections straight into DTOs, without change tracking.</summary>
public interface IUserReader
{
    /// <summary>The user as the signed-in user sees themselves, which every personal settings change answers with.</summary>
    Task<CurrentUser?> FindCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
}
