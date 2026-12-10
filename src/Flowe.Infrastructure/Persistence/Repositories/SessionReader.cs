// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class SessionReader(FloweDbContext db) : ISessionReader
{
    public async Task<CurrentSession?> GetCurrentAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var found = await db.Sessions.AsNoTracking()
            .Where(session => session.Id == sessionId)
            .Join(db.Users.AsNoTracking(), session => session.UserId, user => user.Id, (session, user) => new { user, session.CsrfToken })
            .SingleOrDefaultAsync(cancellationToken);

        return found is null ? null : new CurrentSession(UserReader.CurrentUserOf(found.user), found.CsrfToken);
    }
}
