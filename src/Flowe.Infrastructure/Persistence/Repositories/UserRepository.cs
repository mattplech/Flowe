// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Users;
using Flowe.Domain.Users;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(FloweDbContext db, UnitOfWork unitOfWork) : IUserRepository
{
    public void Add(User user)
    {
        db.Users.Add(user);
        db.UsernameClaims.Add(UsernameClaim.For(user));
    }

    public async Task<User?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Users.FindAsync([id], cancellationToken);
    }

    public async Task LockAsync(Guid id, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        await db.Users.Where(user => user.Id == id).ForNoKeyUpdate(LockLevel.User).Select(user => user.Id).ToListAsync(cancellationToken);
    }

    public async Task<User?> FindBySignInNameAsync(string name, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var claimedName = Username.Normalize(name);
        return await db.Users
            .Where(user => db.UsernameClaims.Any(claim => claim.Name == claimedName && claim.UserId == user.Id))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
