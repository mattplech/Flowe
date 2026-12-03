// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Projects;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class ProjectReader(FloweDbContext db) : IProjectReader
{
    public async Task<IReadOnlyList<ProjectSummary>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await Summaries(db.Projects.Where(project => project.Members.Any(member => member.UserId == userId)))
            .ToListAsync(cancellationToken);
        return [.. rows.Select(ToSummary).OrderByDescending(summary => summary.LastChangedAt).ThenBy(summary => summary.Key, StringComparer.Ordinal)];
    }

    public async Task<ProjectSummary?> FindSummaryAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var row = await Summaries(db.Projects.Where(project => project.Id == projectId)).SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : ToSummary(row);
    }

    private IQueryable<SummaryRow> Summaries(IQueryable<Project> projects) =>
        from project in projects.AsNoTracking()
        from owner in project.Members.Where(member => member.RoleId == ProjectRole.Owner.Id)
        join user in db.Users.AsNoTracking() on owner.UserId equals user.Id
        join lastChange in db.ProjectLastChanges.AsNoTracking() on project.Id equals lastChange.ProjectId
        select new SummaryRow(
            project.Id,
            project.Key,
            project.Name,
            project.Color,
            user.Id,
            user.Username,
            user.DisplayName,
            lastChange.ChangedAt);

    // The value objects are stored through converters, so their text is read after the query.
    // Tasks arrive with the board; until then no project has any.
    private static ProjectSummary ToSummary(SummaryRow row) => new(
        row.Id,
        row.Key.Value,
        row.Name.Value,
        row.Color.ToContract(),
        new UserSummary(row.OwnerId, row.OwnerUsername.Value, row.OwnerDisplayName.Value),
        TaskCount: 0,
        row.LastChangedAt);

    private sealed record SummaryRow(
        Guid Id,
        ProjectKey Key,
        ProjectName Name,
        PaletteColor Color,
        Guid OwnerId,
        Username OwnerUsername,
        DisplayName OwnerDisplayName,
        DateTimeOffset LastChangedAt);
}
