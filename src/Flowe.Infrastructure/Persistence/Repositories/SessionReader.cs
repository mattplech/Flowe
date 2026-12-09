// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Contracts;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class SessionReader(FloweDbContext db) : ISessionReader
{
    public async Task<CurrentSession?> GetCurrentAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var found = await db.Sessions.AsNoTracking()
            .Where(session => session.Id == sessionId)
            .Join(
                db.Users.AsNoTracking(),
                session => session.UserId,
                user => user.Id,
                (session, user) => new { user.Id, user.Username, user.DisplayName, user.SystemRole, session.CsrfToken })
            .SingleOrDefaultAsync(cancellationToken);

        // The value objects are stored through converters, so their text is read after the query.
        return found is null
            ? null
            : new CurrentSession(
                new CurrentUser(
                    found.Id,
                    found.Username.Value,
                    found.DisplayName.Value,
                    [.. SystemRoles.PermissionsOf(found.SystemRole).Order().Select(permission => permission.ToContract())]),
                found.CsrfToken);
    }
}
