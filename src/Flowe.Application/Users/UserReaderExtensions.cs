// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;

namespace Flowe.Application.Users;

internal static class UserReaderExtensions
{
    /// <summary>The signed-in user after a change of their own, which can't have deleted them.</summary>
    public static async Task<CurrentUser> CurrentUserAsync(this IUserReader reader, Guid userId, CancellationToken cancellationToken) =>
        await reader.FindCurrentUserAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user can be read after changing their settings.");
}
