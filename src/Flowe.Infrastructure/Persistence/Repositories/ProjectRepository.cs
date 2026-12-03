// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Projects;
using Flowe.Domain.Columns;
using Flowe.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class ProjectRepository(FloweDbContext db, UnitOfWork unitOfWork) : IProjectRepository
{
    public void Add(Project project, IReadOnlyList<Column> columns)
    {
        db.Projects.Add(project);
        db.Columns.AddRange(columns);
        db.ProjectKeys.Add(new ProjectKeyClaim { Key = project.Key.Value, ProjectId = project.Id });
        db.ProjectTaskCounters.Add(new ProjectTaskCounter { ProjectId = project.Id });
        db.ProjectLastChanges.Add(new ProjectLastChange { ProjectId = project.Id, ChangedAt = project.CreatedAt });
    }

    public async Task<IReadOnlySet<string>> FindTakenKeysAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var taken = await db.ProjectKeys
            .Where(claim => keys.Contains(claim.Key))
            .Select(claim => claim.Key)
            .ToListAsync(cancellationToken);
        return taken.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<int> CountOwnedAsync(Guid userId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Projects.CountAsync(
            project => project.Members.Any(member => member.UserId == userId && member.RoleId == ProjectRole.Owner.Id),
            cancellationToken);
    }
}
