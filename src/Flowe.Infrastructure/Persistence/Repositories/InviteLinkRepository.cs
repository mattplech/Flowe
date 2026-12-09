// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Invites;
using Flowe.Domain.Invites;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class InviteLinkRepository(FloweDbContext db, UnitOfWork unitOfWork) : IInviteLinkRepository
{
    public void Add(InviteLink link) => db.InviteLinks.Add(link);

    public async Task<InviteLink?> GetForUseAsync(string tokenHash, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.InviteLinks
            .Where(link => link.TokenHash == tokenHash)
            .ForNoKeyUpdate(LockLevel.InviteLink)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<InviteLink?> GetForRevokeAsync(Guid id, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.InviteLinks
            .Where(link => link.Id == id)
            .ForNoKeyUpdate(LockLevel.InviteLink)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public void Remove(InviteLink link) => db.InviteLinks.Remove(link);

    public async Task<int> DeleteExpiredUnusedAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.InviteLinks
            .Where(link => link.UsedAt == null && link.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
