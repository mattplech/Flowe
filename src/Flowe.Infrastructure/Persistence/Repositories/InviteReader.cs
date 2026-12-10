// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Invites;
using Flowe.Application.Invites.ListInvites;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class InviteReader(FloweDbContext db) : IInviteReader
{
    public async Task<InviteList> ListAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var active = await (
            from link in db.InviteLinks.AsNoTracking()
            where link.UsedAt == null && link.ExpiresAt > now
            join creator in db.Users.AsNoTracking() on link.CreatedByUserId equals creator.Id
            orderby link.CreatedAt descending, link.Id descending
            select new { link.Id, CreatorId = creator.Id, CreatorUsername = creator.Username, CreatorDisplayName = creator.DisplayName, link.CreatedAt, link.ExpiresAt })
            .ToListAsync(cancellationToken);

        var used = await (
            from link in db.InviteLinks.AsNoTracking()
            where link.UsedAt != null
            join creator in db.Users.AsNoTracking() on link.CreatedByUserId equals creator.Id
            join user in db.Users.AsNoTracking() on link.UsedByUserId equals user.Id
            orderby link.UsedAt descending, link.Id descending
            select new
            {
                link.Id,
                UserId = user.Id,
                user.Username,
                user.DisplayName,
                UsedAt = link.UsedAt!.Value,
                CreatorId = creator.Id,
                CreatorUsername = creator.Username,
                CreatorDisplayName = creator.DisplayName,
                link.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        // The value objects are stored through converters, so their text is read after the query.
        return new InviteList(
            [.. active.Select(row => new ActiveInvite(row.Id, Summary(row.CreatorId, row.CreatorUsername, row.CreatorDisplayName), row.CreatedAt, row.ExpiresAt))],
            [
                .. used.Select(row => new UsedInvite(
                    row.Id,
                    Summary(row.UserId, row.Username, row.DisplayName),
                    row.UsedAt,
                    Summary(row.CreatorId, row.CreatorUsername, row.CreatorDisplayName),
                    row.CreatedAt)),
            ]);
    }

    public Task<bool> IsUsableAsync(string tokenHash, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.InviteLinks.AsNoTracking()
            .AnyAsync(link => link.TokenHash == tokenHash && link.UsedAt == null && link.ExpiresAt > now, cancellationToken);

    private static UserSummary Summary(Guid id, Username username, DisplayName displayName) =>
        new(id, username.Value, displayName.Value);
}
