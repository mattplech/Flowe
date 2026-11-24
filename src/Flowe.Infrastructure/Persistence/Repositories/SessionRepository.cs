// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Domain.Sessions;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class SessionRepository(FloweDbContext db, UnitOfWork unitOfWork) : ISessionRepository
{
    public void Add(Session session) => db.Sessions.Add(session);

    public async Task<Session?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Sessions.FindAsync([id], cancellationToken);
    }

    public async Task<(Session Session, User User)?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        var found = await db.Sessions.AsNoTracking()
            .Where(session => session.TokenHash == tokenHash)
            .Join(db.Users.AsNoTracking(), session => session.UserId, user => user.Id, (session, user) => new { session, user })
            .SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : (found.session, found.user);
    }

    public Task RecordActivityAsync(Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Sessions
            .Where(session => session.Id == sessionId && session.LastActivityAt < now)
            .ExecuteUpdateAsync(session => session.SetProperty(s => s.LastActivityAt, now), cancellationToken);

    public async Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Sessions.Where(session => session.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
    }
}
