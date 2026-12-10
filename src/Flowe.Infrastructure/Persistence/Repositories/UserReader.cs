// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Users;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class UserReader(FloweDbContext db) : IUserReader
{
    public async Task<CurrentUser?> FindCurrentUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, cancellationToken) is { } user
            ? CurrentUserOf(user)
            : null;

    /// <summary>
    /// The value objects are stored through converters, so the user is read whole and its text
    /// taken afterwards; it is one row.
    /// </summary>
    public static CurrentUser CurrentUserOf(User user) =>
        new(
            user.Id,
            user.Username.Value,
            user.DisplayName.Value,
            [.. user.SystemPermissions.Order().Select(permission => permission.ToContract())],
            user is { AvatarFileId: { } fileId, AvatarThumbnailFileId: { } thumbnailFileId } ? new Avatar(fileId, thumbnailFileId) : null,
            user.Preferences.ToContract(user.TimeZone));
}
