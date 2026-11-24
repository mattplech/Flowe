// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Work;
using Flowe.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Flowe.Infrastructure.Accounts;

/// <summary>Passwords, hashed with Identity's PBKDF2 hasher under the work limiter (ADR 0012, ADR 0018).</summary>
internal sealed class AccountCredentials(
    FloweDbContext db,
    UnitOfWork unitOfWork,
    IPasswordHasher<Account> hasher,
    PasswordDecoy decoy,
    IWorkLimiter workLimiter) : IAccountCredentials
{
    public Task<string> HashPasswordAsync(string password, CancellationToken cancellationToken) =>
        workLimiter.RunAsync(WorkKind.PasswordHashing, () => hasher.HashPassword(decoy.Account, password), cancellationToken);

    public void AddAccount(Guid userId, string passwordHash) =>
        db.Accounts.Add(new Account { Id = userId, PasswordHash = passwordHash });

    public async Task<bool> VerifyPasswordAsync(Guid? userId, string password, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var account = userId is { } id ? await db.Accounts.FindAsync([id], cancellationToken) : null;

        // Without an account, the decoy is checked instead: the same work, and never a match.
        var checkedAccount = account ?? decoy.Account;
        var result = await workLimiter.RunAsync(
            WorkKind.PasswordHashing,
            () => hasher.VerifyHashedPassword(checkedAccount, checkedAccount.PasswordHash, password),
            cancellationToken);
        return account is not null && result != PasswordVerificationResult.Failed;
    }
}
